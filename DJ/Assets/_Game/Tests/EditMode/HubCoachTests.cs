using DeckRogue.Core;
using DeckRogue.Core.Meta;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    public sealed class HubCoachTests
    {
        [SetUp]
        public void English()
        {
            Locale.Set(Locale.English);
        }

        [Test]
        public void Pads_AdvancesWhenTheyMove()
        {
            HubCoach coach = new HubCoach();
            coach.Observe(Street());

            HubCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(HubSpotlight.Pads, card.Spotlight);
            Assert.IsTrue(card.RequiresAction);

            HubSignals moved = Street();
            moved.Moved = true;
            coach.Observe(moved);

            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(HubSpotlight.Gear, card.Spotlight);
        }

        [Test]
        public void Gear_StaysUntilTheShopOpens()
        {
            HubCoach coach = new HubCoach();
            ShowGear(coach);

            HubCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(HubSpotlight.Gear, card.Spotlight);
            Assert.IsTrue(card.RequiresAction);

            coach.Observe(Street());
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(HubSpotlight.Gear, card.Spotlight);

            HubSignals shop = Street();
            shop.InShop = true;
            coach.Observe(shop);
            coach.Observe(shop);

            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(HubSpotlight.Decks, card.Spotlight);
            Assert.IsFalse(card.RequiresAction);
        }

        [Test]
        public void ShopFirst_SkipsToTheCards()
        {
            HubCoach coach = new HubCoach();
            HubSignals shop = Street();
            shop.InShop = true;
            coach.Observe(shop);
            coach.Observe(shop);
            coach.Observe(shop);

            HubCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(HubSpotlight.Decks, card.Spotlight);
            Assert.IsTrue(coach.WasShown);
        }

        [Test]
        public void Decks_NextThenTheStreetDoor()
        {
            HubCoach coach = new HubCoach();
            ShowDecks(coach);

            HubSignals stay = Street();
            stay.InShop = true;
            coach.Observe(stay);

            HubCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(HubSpotlight.Decks, card.Spotlight);

            stay.Acknowledged = true;
            coach.Observe(stay);
            coach.Observe(stay);

            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(HubSpotlight.Street, card.Spotlight);
            Assert.IsTrue(card.RequiresAction);
            StringAssert.Contains("back to the street", card.Body);
        }

        [Test]
        public void StreetDoor_AdvancesWhenTheyLeave()
        {
            HubCoach coach = new HubCoach();
            ShowStreet(coach);
            coach.Observe(Street());

            HubCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(HubSpotlight.Dog, card.Spotlight);
            Assert.IsFalse(coach.IsFinished);
        }

        [Test]
        public void Dog_HoldsInTheAlley_ThenPointsAtTheBooth()
        {
            HubCoach coach = new HubCoach();
            ShowDog(coach);

            HubSignals alley = Street();
            alley.InAlley = true;
            coach.Observe(alley);

            HubCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(HubSpotlight.Dog, card.Spotlight);

            coach.Observe(Street());
            coach.Observe(Street());

            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(HubSpotlight.Booth, card.Spotlight);
            Assert.IsTrue(card.RequiresAction);
        }

        [Test]
        public void Dog_AlreadyWalked_WaitsForNext()
        {
            HubCoach coach = new HubCoach();
            ToDogUnshown(coach);

            HubSignals used = Street();
            used.WalkAvailable = false;
            coach.Observe(used);

            HubCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(HubSpotlight.Dog, card.Spotlight);
            Assert.IsFalse(card.RequiresAction);
            StringAssert.Contains("Already walked", card.Body);

            coach.Observe(used);
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(HubSpotlight.Dog, card.Spotlight);

            used.Acknowledged = true;
            coach.Observe(used);
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(HubSpotlight.Booth, card.Spotlight);
        }

        [Test]
        public void AlleyBeforeTheDogCard_DoesNotCount()
        {
            HubCoach coach = new HubCoach();
            ToDogUnshown(coach);

            HubSignals alley = Street();
            alley.InAlley = true;
            coach.Observe(alley);
            coach.Observe(Street());

            HubCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(HubSpotlight.Dog, card.Spotlight);
            Assert.IsTrue(card.RequiresAction);
        }

        [Test]
        public void AlleyDuringPads_DoesNotSkip()
        {
            HubCoach coach = new HubCoach();
            HubSignals alley = Street();
            alley.InAlley = true;
            alley.SpotlightVisible = false;

            for (int i = 0; i < 20; i++)
                coach.Observe(alley);

            HubCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(HubSpotlight.Pads, card.Spotlight);
            Assert.IsFalse(coach.WasShown);
        }

        [Test]
        public void HiddenPads_SkipAfterTheLimit()
        {
            HubCoach coach = new HubCoach();
            HubSignals hidden = Street();
            hidden.SpotlightVisible = false;

            for (int i = 0; i < HubCoach.MissingSpotlightLimit - 1; i++)
                coach.Observe(hidden);

            HubCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(HubSpotlight.Pads, card.Spotlight);

            coach.Observe(hidden);
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(HubSpotlight.Gear, card.Spotlight);
        }

        [Test]
        public void DogInTheShop_DoesNotSkipWhileTheAnchorIsMissing()
        {
            HubCoach coach = new HubCoach();
            ToDogUnshown(coach);

            HubSignals shop = Street();
            shop.InShop = true;
            shop.SpotlightVisible = false;
            for (int i = 0; i < 20; i++)
                coach.Observe(shop);

            HubCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(HubSpotlight.Dog, card.Spotlight);
        }

        [Test]
        public void Booth_FinishesWhenTheDoorOpens()
        {
            HubCoach coach = new HubCoach();
            ShowBooth(coach);

            HubSignals door = Street();
            door.BoothEntered = true;
            coach.Observe(door);

            Assert.IsTrue(coach.IsFinished);
            Assert.IsTrue(coach.WasShown);
            HubCard card;
            Assert.IsFalse(coach.TryGetCard(out card));
        }

        [Test]
        public void Booth_OnTheFirstFrame_Finishes()
        {
            HubCoach coach = new HubCoach();
            ToBoothUnshown(coach);

            HubSignals door = Street();
            door.BoothEntered = true;
            coach.Observe(door);

            Assert.IsTrue(coach.IsFinished);
            Assert.IsTrue(coach.WasShown);
        }

        [Test]
        public void Russian_UsesTheShortLine()
        {
            Locale.Set(Locale.Russian);
            try
            {
                HubCoach coach = new HubCoach();
                coach.Observe(Street());

                HubCard card;
                Assert.IsTrue(coach.TryGetCard(out card));
                StringAssert.Contains("стрелку", card.Body);
            }
            finally
            {
                Locale.Set(Locale.English);
            }
        }

        private static void ShowGear(HubCoach coach)
        {
            coach.Observe(Street());
            HubSignals moved = Street();
            moved.Moved = true;
            coach.Observe(moved);
            coach.Observe(Street());
        }

        private static void ShowDecks(HubCoach coach)
        {
            ShowGear(coach);
            HubSignals shop = Street();
            shop.InShop = true;
            coach.Observe(shop);
            coach.Observe(shop);
        }

        private static void ShowStreet(HubCoach coach)
        {
            ShowDecks(coach);
            HubSignals next = Street();
            next.InShop = true;
            next.Acknowledged = true;
            coach.Observe(next);
            coach.Observe(next);
        }

        private static void ToDogUnshown(HubCoach coach)
        {
            ShowStreet(coach);
            coach.Observe(Street());
        }

        private static void ShowDog(HubCoach coach)
        {
            ToDogUnshown(coach);
            coach.Observe(Street());
        }

        private static void ToBoothUnshown(HubCoach coach)
        {
            ShowDog(coach);
            HubSignals alley = Street();
            alley.InAlley = true;
            coach.Observe(alley);
            coach.Observe(Street());
        }

        private static void ShowBooth(HubCoach coach)
        {
            ToBoothUnshown(coach);
            coach.Observe(Street());
        }

        private static HubSignals Street()
        {
            return new HubSignals
            {
                SpotlightVisible = true,
                WalkAvailable = true
            };
        }
    }
}
