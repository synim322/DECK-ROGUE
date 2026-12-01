using System;
using DeckRogue.Core;
using DeckRogue.Core.Run;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    /// <summary>
    /// DJ-129. A loss is one heard fault. A win, an empty id, and cue_ready stay silent.
    /// </summary>
    public sealed class LossFaultTests
    {
        [SetUp]
        public void EnglishByDefault()
        {
            Locale.Set(Locale.English);
        }

        [TearDown]
        public void RestoreEnglish()
        {
            Locale.Set(Locale.English);
        }

        [Test]
        public void MissedTaste_SaysTheRoomDidNotHearItsTaste()
        {
            AssertEnglish(LossFault.Kind.MissedTaste, "the room did not hear its taste", MissedTasteIds);
        }

        [Test]
        public void DoubleBass_SaysTwoBassesAtOnce()
        {
            AssertEnglish(LossFault.Kind.DoubleBass, "two basses at once", DoubleBassIds);
        }

        [Test]
        public void Silence_SaysTheFloorHeardSilence()
        {
            AssertEnglish(LossFault.Kind.Silence, "the floor heard silence", SilenceIds);
        }

        [Test]
        public void FloorUnbuilt_SaysTheFloorNeverFilled()
        {
            Assert.AreEqual("signal_surge", Act1RunDirector.ReasonSignalSurge);
            Assert.AreEqual(LossFault.Kind.FloorUnbuilt, LossFault.Of(Act1RunDirector.ReasonSignalSurge));
            AssertEnglish(LossFault.Kind.FloorUnbuilt, "the floor never filled", FloorUnbuiltIds);
        }

        [Test]
        public void WinsCueAndEmpty_SayNothing()
        {
            AssertEnglish(LossFault.Kind.None, "", SilentIds);
        }

        [Test]
        public void Russian_NamesTheFourFaults()
        {
            Locale.Set(Locale.Russian);

            Assert.AreEqual(LossFault.Kind.FloorUnbuilt, LossFault.Of(Act1RunDirector.ReasonMixBroken));
            Assert.AreEqual("зал так и не собрался", LossFault.Line(Act1RunDirector.ReasonMixBroken));
            Assert.AreEqual(LossFault.Kind.MissedTaste, LossFault.Of(Act1RunDirector.ReasonRoomUnanswered));
            Assert.AreEqual("зал не услышал свой вкус", LossFault.Line(Act1RunDirector.ReasonRoomUnanswered));
            Assert.AreEqual(LossFault.Kind.Silence, LossFault.Of(Act1RunDirector.ReasonHypeFloor));
            Assert.AreEqual("пол услышал тишину", LossFault.Line(Act1RunDirector.ReasonHypeFloor));
            Assert.AreEqual(LossFault.Kind.DoubleBass, LossFault.Of(Act1RunDirector.ReasonPierBass));
            Assert.AreEqual("два баса сразу", LossFault.Line(Act1RunDirector.ReasonPierBass));

            Locale.Set(Locale.English);
            Assert.AreEqual("the floor never filled", LossFault.Line(Act1RunDirector.ReasonMixBroken));
            Assert.AreEqual("the room did not hear its taste", LossFault.Line(Act1RunDirector.ReasonRoomUnanswered));
            Assert.AreEqual("the floor heard silence", LossFault.Line(Act1RunDirector.ReasonHypeFloor));
            Assert.AreEqual("two basses at once", LossFault.Line(Act1RunDirector.ReasonPierBass));
        }

        [Test]
        public void Lines_OmitCueAndHype_AndHaveNoTrailingPeriod()
        {
            AssertPlayerFacing();
            Locale.Set(Locale.Russian);
            AssertPlayerFacing();
        }

        [Test]
        public void Kind_NumbersNoneThenTheFourFaults()
        {
            Assert.AreEqual(0, (int)LossFault.Kind.None);
            Assert.AreEqual(1, (int)LossFault.Kind.MissedTaste);
            Assert.AreEqual(2, (int)LossFault.Kind.DoubleBass);
            Assert.AreEqual(3, (int)LossFault.Kind.Silence);
            Assert.AreEqual(4, (int)LossFault.Kind.FloorUnbuilt);
        }

        private static readonly string[] MissedTasteIds =
        {
            Act1RunDirector.ReasonRoomUnanswered,
            Act1RunDirector.ReasonCathedralEcho,
            Act1RunDirector.ReasonFestivalSurge
        };

        private static readonly string[] DoubleBassIds =
        {
            Act1RunDirector.ReasonPierBass,
            Act1RunDirector.ReasonBassRule
        };

        private static readonly string[] SilenceIds =
        {
            Act1RunDirector.ReasonHypeFloor
        };

        private static readonly string[] FloorUnbuiltIds =
        {
            Act1RunDirector.ReasonMixBroken,
            Act1RunDirector.ReasonTimeout,
            Act1RunDirector.ReasonSignalLock,
            Act1RunDirector.ReasonThroneLock,
            Act1RunDirector.ReasonFestivalLock,
            Act1RunDirector.ReasonDreamStale,
            Act1RunDirector.ReasonWarehouseRule,
            Act1RunDirector.ReasonSignalSurge,
            Act1RunDirector.ReasonThroneSurge,
            Act1RunDirector.ReasonRaveDrop,
            Act1RunDirector.ReasonExchangeUnpaid,
            Act1RunDirector.ReasonRelayLine
        };

        private static readonly string[] SilentIds =
        {
            null,
            "",
            Act1RunDirector.ReasonTargetMet,
            Act1RunDirector.ReasonAct1Clear,
            Act1RunDirector.ReasonSignalClear,
            Act1RunDirector.ReasonThroneClear,
            Act1RunDirector.ReasonCampaignClear,
            "cue_ready"
        };

        private static void AssertEnglish(LossFault.Kind kind, string line, string[] reasonIds)
        {
            for (int i = 0; i < reasonIds.Length; i++)
            {
                string reasonId = reasonIds[i];
                string label = reasonId ?? "<null>";
                Assert.AreEqual(kind, LossFault.Of(reasonId), label);
                Assert.AreEqual(line, LossFault.Line(reasonId), label);
            }
        }

        private static void AssertPlayerFacing()
        {
            string language = Locale.Current;
            AssertPlayerFacing(language, MissedTasteIds);
            AssertPlayerFacing(language, DoubleBassIds);
            AssertPlayerFacing(language, SilenceIds);
            AssertPlayerFacing(language, FloorUnbuiltIds);
            AssertPlayerFacing(language, SilentIds);
        }

        private static void AssertPlayerFacing(string language, string[] reasonIds)
        {
            for (int i = 0; i < reasonIds.Length; i++)
            {
                string reasonId = reasonIds[i];
                string label = language + " " + (reasonId ?? "<null>");
                string line = LossFault.Line(reasonId);
                Assert.IsNotNull(line, label);
                Assert.IsFalse(line.EndsWith(".", StringComparison.Ordinal), label + " / " + line);
                if (line.Length == 0)
                    continue;
                Assert.IsFalse(Contains(line, "cue"), label + " / " + line);
                Assert.IsFalse(Contains(line, "кью"), label + " / " + line);
                Assert.IsFalse(Contains(line, "hype"), label + " / " + line);
                Assert.IsFalse(Contains(line, "хайп"), label + " / " + line);
            }
        }

        private static bool Contains(string line, string token)
        {
            return line.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
