using DeckRogue.Core;
using DeckRogue.Core.Meta;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    public sealed class DeckBuffTests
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
        public void SixDecks_SayTheGestureTheyAlreadyScore()
        {
            AssertBoth(
                DeckCatalog.StarterId,
                "Clean pass +8. Drop +12. Two basses \u22126.",
                "Чистый переход +8. Дроп +12. Два баса \u22126.");
            AssertBoth(
                DeckCatalog.FilterId,
                "Sweep the highs; reopen on a phrase +4.",
                "Убери верх; открой фильтр в фразу +4.");
            AssertBoth(
                DeckCatalog.StemsId,
                "Isolate drums or music; return a stem +3.",
                "Оставь ударные или мелодию; верни слой +3.");
            AssertBoth(
                DeckCatalog.LoopId,
                "Repeat 1/2/4 bars; 8 exits. Short loop +2.",
                "Повтори 1/2/4 такта; 8 — выход. Петля +2.");
            AssertBoth(
                DeckCatalog.CueId,
                "Reset the quiet deck on a bar. Prepared pass +2.",
                "Верни тихую деку к началу в такт. Переход с кью +2.");
            AssertBoth(
                DeckCatalog.HardCutId,
                "CUT: two chops on the tops, bass stays. Phrase cut +8.",
                "CUT: два среза верхов, бас ровный. Рез в фразу +8.");
        }

        [Test]
        public void SpareLeashUnknownAndEmpty_SayNothing()
        {
            Assert.AreEqual("", DeckCatalog.BuffLine(DeckCatalog.SpareLeashId));
            Assert.AreEqual("", DeckCatalog.BuffLine(null));
            Assert.AreEqual("", DeckCatalog.BuffLine(""));
            Assert.AreEqual("", DeckCatalog.BuffLine("deck_nope"));

            Locale.Set(Locale.Russian);
            Assert.AreEqual("", DeckCatalog.BuffLine(DeckCatalog.SpareLeashId));
            Assert.AreEqual("", DeckCatalog.BuffLine(null));
            Assert.AreEqual("", DeckCatalog.BuffLine(""));
            Assert.AreEqual("", DeckCatalog.BuffLine("deck_nope"));
        }

        [Test]
        public void Lines_OmitPercentAndHype_AndHardCutIsNotPlusFour()
        {
            AssertPlain();
            Locale.Set(Locale.Russian);
            AssertPlain();
        }

        private static void AssertBoth(string id, string english, string russian)
        {
            Locale.Set(Locale.English);
            Assert.AreEqual(english, DeckCatalog.BuffLine(id));
            Locale.Set(Locale.Russian);
            Assert.AreEqual(russian, DeckCatalog.BuffLine(id));
        }

        private static void AssertPlain()
        {
            string[] ids =
            {
                DeckCatalog.StarterId,
                DeckCatalog.FilterId,
                DeckCatalog.StemsId,
                DeckCatalog.LoopId,
                DeckCatalog.CueId,
                DeckCatalog.HardCutId
            };

            for (int i = 0; i < ids.Length; i++)
            {
                string line = DeckCatalog.BuffLine(ids[i]);
                Assert.IsFalse(line.Contains("%"));
                Assert.IsFalse(line.Contains("hype"));
                Assert.IsFalse(line.Contains("хайп"));
            }

            Assert.IsFalse(DeckCatalog.BuffLine(DeckCatalog.HardCutId).Contains("+4"));
        }
    }
}
