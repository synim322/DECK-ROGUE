using DeckRogue.Core;
using DeckRogue.Core.Audio;
using DeckRogue.Core.Run;
using DeckRogue.Core.Save;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    public sealed class LocaleTests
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
        public void Default_IsEnglishEverywhere()
        {
            Assert.AreEqual("Neon Basement", CampaignCatalog.DisplayName(Act1ClubIds.NeonBasement));
            Assert.AreEqual("Promoter", CampaignCast.RoleName(CampaignCast.Mira.Id, CampaignCast.Mira.Role));
            StringAssert.StartsWith("club ", SamplePlace());
            StringAssert.Contains("already playing", FreshCoachBody());
            StringAssert.Contains("One chair in the center", TrackAura.CardBody(TrackAura.AmberBloomId));
            StringAssert.Contains("thousand nights", CampaignStory.IntroPages[0].Body);
        }

        [Test]
        public void Russian_SwitchesShellStoryCoachAndPlace()
        {
            Locale.Set(Locale.Russian);

            Assert.AreEqual("Неоновый подвал", CampaignCatalog.DisplayName(Act1ClubIds.NeonBasement));
            Assert.AreEqual("Промоутер", CampaignCast.RoleName(CampaignCast.Mira.Id, CampaignCast.Mira.Role));
            string[] route = Act1Route.Build(7);
            StringAssert.StartsWith("клуб ", SamplePlace());
            StringAssert.Contains(CampaignCatalog.DisplayName(route[0]), SamplePlace());
            Assert.IsFalse(FreshCoachBody().Contains("already playing"));
            Assert.AreEqual("Слушай", FreshCoachTitle());
            StringAssert.Contains("Один стул в центре", TrackAura.CardBody(TrackAura.AmberBloomId));
            Assert.IsFalse(TrackAura.CardBody(TrackAura.AmberBloomId).Contains("One chair"));
            StringAssert.Contains("тысяча ночей", CampaignStory.IntroPages[0].Body);
            StringAssert.Contains("Промоутер", CampaignStory.IntroPages[0].SpeakerBadge);
            Assert.AreEqual("Хаус", UiSpeech.Genre("House"));
            Assert.AreEqual("Чистый переход", UiSpeech.Score("CleanTransition"));

            Locale.Set(Locale.English);
            Assert.AreEqual("Neon Basement", CampaignCatalog.DisplayName(Act1ClubIds.NeonBasement));
            StringAssert.StartsWith("club ", SamplePlace());
        }

        private static string SamplePlace()
        {
            var checkpoint = RunCheckpoint.CreateEmpty();
            checkpoint.Active = true;
            checkpoint.Seed = 7;
            checkpoint.ClubIndex = 0;
            checkpoint.Phase = RunPhase.Performing;
            return checkpoint.PlaceLine();
        }

        private static string FreshCoachBody()
        {
            var coach = new FirstNightCoach();
            CoachCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            return card.Body;
        }

        private static string FreshCoachTitle()
        {
            var coach = new FirstNightCoach();
            CoachCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            return card.Title;
        }
    }
}
