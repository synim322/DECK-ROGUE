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
                "Filter into phrase +4. The floor sways.",
                "Фильтр в фразу +4. Зал качается.");
            AssertBoth(
                DeckCatalog.StemsId,
                "Stem return / line lift +3. In-step dancing.",
                "Возврат полосы / линии +3. Зал шагает.");
            AssertBoth(
                DeckCatalog.LoopId,
                "Loop 1/2/4 bars +2. The floor crouches.",
                "Петли 1/2/4 такта +2. Зал приседает.");
            AssertBoth(
                DeckCatalog.CueId,
                "Cue request +3. Prepared pass +2. Hands answer.",
                "Кью по запросу +3. Переход с кью +2. Руки волной.");
            AssertBoth(
                DeckCatalog.HardCutId,
                "Phrase cut +8. All controls. Hands up.",
                "Рез в фразу +8. Полный пульт. Руки вверх.");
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
