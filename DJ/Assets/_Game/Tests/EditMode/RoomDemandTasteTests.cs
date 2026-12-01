using DeckRogue.Core.Run;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    /// <summary>
    /// Door taste is the GenreFits list. Ids are data, so this test does not touch Locale.
    /// </summary>
    public sealed class RoomDemandTasteTests
    {
        [Test]
        public void Genres_AllCampaignClubs_AreNonEmptyAndFit()
        {
            string[] clubs = CampaignClubs();
            Assert.AreEqual(12, clubs.Length);
            for (int i = 0; i < clubs.Length; i++)
            {
                string[] genres = RoomDemand.Genres(clubs[i]);
                Assert.IsNotNull(genres, clubs[i]);
                Assert.Greater(genres.Length, 0, clubs[i]);
                for (int g = 0; g < genres.Length; g++)
                    Assert.IsTrue(RoomDemand.GenreFits(clubs[i], genres[g]), clubs[i] + " / " + genres[g]);
            }
        }

        [Test]
        public void Genres_Neon_IncludesHouse_InStableOrder()
        {
            CollectionAssert.AreEqual(
                new[] { "House", "Deep House", "Electro House", "Acid House" },
                RoomDemand.Genres(Act1ClubIds.NeonBasement));
        }

        [Test]
        public void Genres_TechHouse_FitsNowhere()
        {
            string[] clubs = CampaignClubs();
            for (int i = 0; i < clubs.Length; i++)
            {
                Assert.IsFalse(RoomDemand.GenreFits(clubs[i], "Tech House"), clubs[i]);
                CollectionAssert.DoesNotContain(RoomDemand.Genres(clubs[i]), "Tech House");
            }
        }

        [Test]
        public void Genres_Unknown_IsEmpty()
        {
            Assert.AreEqual(0, RoomDemand.Genres(null).Length);
            Assert.AreEqual(0, RoomDemand.Genres("").Length);
            Assert.AreEqual(0, RoomDemand.Genres("club_no_such_room").Length);
        }

        private static string[] CampaignClubs()
        {
            return new[]
            {
                Act1ClubIds.NeonBasement,
                Act1ClubIds.WarehousePulse,
                Act1ClubIds.BassFactory,
                Act1ClubIds.TheSignal,
                CampaignClubIds.DreamLounge,
                CampaignClubIds.RaveDistrict,
                CampaignClubIds.ChromePier,
                CampaignClubIds.TheStaticThrone,
                CampaignClubIds.GlassCathedral,
                CampaignClubIds.NightExchange,
                CampaignClubIds.RoofRelay,
                CampaignClubIds.FinalFestival,
            };
        }
    }
}
