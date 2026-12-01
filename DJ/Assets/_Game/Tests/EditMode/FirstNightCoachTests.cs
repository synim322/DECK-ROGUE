using DeckRogue.Core.Meta;
using DeckRogue.Core.Run;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    public sealed class FirstNightCoachTests
    {
        [Test]
        public void Story_HoldsTheLesson()
        {
            FirstNightCoach coach = new FirstNightCoach();
            CoachSignals signals = Visible();
            signals.StoryOpen = true;
            signals.Performing = true;
            signals.PreClub = false;

            coach.Observe(signals);
            coach.Observe(signals);

            CoachCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.StartSet, card.Spotlight);
            Assert.IsFalse(coach.IsFinished);
        }

        [Test]
        public void StartSet_AdvancesWhenTheNightBegins()
        {
            FirstNightCoach coach = new FirstNightCoach();
            coach.Observe(Visible());

            CoachSignals live = Visible();
            live.PreClub = false;
            live.Performing = true;
            coach.Observe(live);

            CoachCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Crate, card.Spotlight);
        }

        [Test]
        public void AlreadyDone_StaysUntilDismissed()
        {
            FirstNightCoach coach = new FirstNightCoach();
            CoachSignals live = Visible();
            live.PreClub = false;
            live.Performing = true;
            coach.Observe(live);

            CoachCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.StartSet, card.Spotlight);
            Assert.IsFalse(card.RequiresAction);
            StringAssert.Contains("already running", card.Body);

            coach.Observe(live);
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.StartSet, card.Spotlight);

            live.Acknowledged = true;
            coach.Observe(live);
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Crate, card.Spotlight);
        }

        [Test]
        public void Crossfader_NeedsARealMoveFromWhereItStarted()
        {
            FirstNightCoach coach = new FirstNightCoach();
            AckUntil(coach, CoachSpotlight.Crossfader);

            CoachSignals parked = Visible();
            parked.Performing = true;
            parked.PreClub = false;
            parked.Crossfader = 0.4f;
            coach.Observe(parked);

            parked.Crossfader = 0.45f;
            coach.Observe(parked);
            CoachCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Crossfader, card.Spotlight);

            parked.Crossfader = 0.6f;
            coach.Observe(parked);
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.DeckBStart, card.Spotlight);
        }

        [Test]
        public void HiddenControl_SkipsAfterTheLimit()
        {
            FirstNightCoach coach = new FirstNightCoach();
            CoachSignals hidden = Visible();
            hidden.SpotlightVisible = false;

            for (int i = 0; i < FirstNightCoach.MissingSpotlightLimit - 1; i++)
                coach.Observe(hidden);

            CoachCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.StartSet, card.Spotlight);

            coach.Observe(hidden);
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Crate, card.Spotlight);
        }

        [Test]
        public void Pause_CompletesWhenTheMenuOpens()
        {
            FirstNightCoach coach = new FirstNightCoach();
            AckUntil(coach, CoachSpotlight.Pause);
            coach.Observe(Visible());

            CoachCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Pause, card.Spotlight);
            Assert.IsTrue(card.RequiresAction);

            CoachSignals ack = Visible();
            ack.Acknowledged = true;
            coach.Observe(ack);
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Pause, card.Spotlight);
            Assert.IsFalse(coach.IsFinished);

            CoachSignals paused = Visible();
            paused.Paused = true;
            coach.Observe(paused);
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Pause, card.Spotlight);

            coach.Observe(Visible());
            Assert.IsTrue(coach.IsFinished);
        }

        [Test]
        public void LeavingTheBooth_EndsTheLesson()
        {
            FirstNightCoach coach = new FirstNightCoach();
            coach.Observe(Visible());
            CoachSignals gone = Visible();
            gone.InBooth = false;
            gone.PreClub = false;
            coach.Observe(gone);
            Assert.IsTrue(coach.IsFinished);
            Assert.IsTrue(coach.WasShown);
            CoachCard card;
            Assert.IsFalse(coach.TryGetCard(out card));
        }

        [Test]
        public void LeavingBeforeTheFirstCard_DoesNotCountAsShown()
        {
            FirstNightCoach coach = new FirstNightCoach();
            CoachSignals gone = Visible();
            gone.InBooth = false;
            gone.PreClub = false;
            coach.Observe(gone);
            Assert.IsTrue(coach.IsFinished);
            Assert.IsFalse(coach.WasShown);
        }

        [Test]
        public void HiddenSkip_DoesNotCountAsShown()
        {
            // A control that never appears must not burn the lesson: the session
            // persists only when WasShown, and the player never saw a card.
            FirstNightCoach coach = new FirstNightCoach();
            CoachSignals hidden = Visible();
            hidden.SpotlightVisible = false;

            for (int step = 0; step < 8; step++)
            {
                for (int i = 0; i < FirstNightCoach.MissingSpotlightLimit; i++)
                    coach.Observe(hidden);
                Assert.IsFalse(coach.WasShown, "after hidden step " + step);
            }

            Assert.IsTrue(coach.IsFinished);
            Assert.IsFalse(coach.WasShown);
        }

        [Test]
        public void Skip_DoesNotFinish()
        {
            FirstNightCoach coach = new FirstNightCoach();
            coach.Observe(Visible());
            coach.Skip();

            Assert.IsFalse(coach.IsFinished);
            Assert.IsTrue(coach.WasShown);
            CoachCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.StartSet, card.Spotlight);
            Assert.IsTrue(card.RequiresAction);
        }

        [Test]
        public void Acknowledge_WalksEverySpotlight()
        {
            FirstNightCoach coach = new FirstNightCoach();
            CoachSpotlight[] order =
            {
                CoachSpotlight.StartSet,
                CoachSpotlight.Crate,
                CoachSpotlight.DeckAStart,
                CoachSpotlight.Crossfader,
                CoachSpotlight.DeckBStart,
                CoachSpotlight.Bass,
                CoachSpotlight.Hype,
                CoachSpotlight.Pause
            };

            for (int i = 0; i < order.Length; i++)
            {
                CoachCard card;
                Assert.IsTrue(coach.TryGetCard(out card), "before show " + i);
                Assert.AreEqual(order[i], card.Spotlight);
                Assert.AreNotEqual(CoachSpotlight.Filter, card.Spotlight);
                Assert.AreEqual(i + 1, card.Number);
                Assert.AreEqual(order.Length, card.Count);
                AdvancePast(coach, order[i]);
            }

            Assert.IsTrue(coach.IsFinished);
        }

        [Test]
        public void Starter_HasNoFilterSpotlight()
        {
            FirstNightCoach coach = new FirstNightCoach();
            CoachCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            StringAssert.Contains("play", card.Body);
            StringAssert.Contains("crossfader", card.Body);
            StringAssert.Contains("bass", card.Body);
            StringAssert.Contains("clears", card.Body);

            bool sawHype = false;
            for (int guard = 0; guard < 12 && !coach.IsFinished; guard++)
            {
                Assert.IsTrue(coach.TryGetCard(out card));
                Assert.AreNotEqual(CoachSpotlight.Filter, card.Spotlight);
                Assert.AreNotEqual(CoachSpotlight.Stems, card.Spotlight);
                Assert.AreNotEqual(CoachSpotlight.Loop, card.Spotlight);
                Assert.AreNotEqual(CoachSpotlight.Cue, card.Spotlight);
                Assert.AreNotEqual(CoachSpotlight.HardCut, card.Spotlight);
                if (card.Spotlight == CoachSpotlight.Hype)
                {
                    sawHype = true;
                    StringAssert.Contains("clears", card.Body);
                    Assert.IsFalse(card.RequiresAction);
                }

                AdvancePast(coach, card.Spotlight);
            }

            Assert.IsTrue(sawHype);
            Assert.IsTrue(coach.IsFinished);
        }

        [Test]
        public void RequiredStep_DoesNotAdvanceOnAcknowledged()
        {
            FirstNightCoach coach = new FirstNightCoach();
            coach.Observe(Visible());

            CoachSignals ack = Visible();
            ack.Acknowledged = true;
            coach.Observe(ack);

            CoachCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.StartSet, card.Spotlight);
            Assert.IsTrue(card.RequiresAction);
            Assert.IsFalse(coach.IsFinished);
        }

        [Test]
        public void FilterLesson_AdvancesOnMixMoved_NotOnAcknowledged()
        {
            FirstNightCoach coach = new FirstNightCoach(CoachLesson.Filter);
            CoachCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Filter, card.Spotlight);
            Assert.AreEqual(1, card.Number);
            Assert.AreEqual(1, card.Count);
            Assert.IsTrue(card.RequiresAction);
            StringAssert.Contains("FILTER", card.Body);

            coach.Observe(Visible());
            CoachSignals ack = Visible();
            ack.Acknowledged = true;
            coach.Observe(ack);
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Filter, card.Spotlight);
            Assert.IsFalse(coach.IsFinished);

            CoachSignals moved = Visible();
            moved.MixMoved = true;
            coach.Observe(moved);
            Assert.IsTrue(coach.IsFinished);
        }

        [Test]
        public void StemsLesson_AdvancesOnMixMoved()
        {
            FirstNightCoach coach = new FirstNightCoach(CoachLesson.Stems);
            CoachCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Stems, card.Spotlight);
            Assert.AreEqual(1, card.Number);
            Assert.AreEqual(1, card.Count);
            Assert.IsTrue(card.RequiresAction);

            coach.Observe(Visible());
            CoachSignals ack = Visible();
            ack.Acknowledged = true;
            coach.Observe(ack);
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Stems, card.Spotlight);
            Assert.IsFalse(coach.IsFinished);

            CoachSignals loopOnly = Visible();
            loopOnly.LoopEngaged = true;
            coach.Observe(loopOnly);
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Stems, card.Spotlight);
            Assert.IsFalse(coach.IsFinished);

            CoachSignals moved = Visible();
            moved.MixMoved = true;
            coach.Observe(moved);
            Assert.IsTrue(coach.IsFinished);
        }

        [Test]
        public void LoopLesson_OneCard_AdvancesOnlyWhenLoopEngaged()
        {
            FirstNightCoach coach = new FirstNightCoach(CoachLesson.Loop);
            CoachCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Loop, card.Spotlight);
            Assert.AreEqual(1, card.Number);
            Assert.AreEqual(1, card.Count);
            Assert.IsTrue(card.RequiresAction);
            StringAssert.Contains("1, 2, 4, or 8", card.Body);
            StringAssert.Contains("deck", card.Body);

            coach.Observe(Visible());
            CoachSignals ack = Visible();
            ack.Acknowledged = true;
            ack.MixMoved = true;
            ack.CueArmed = true;
            ack.HardCut = true;
            coach.Observe(ack);
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Loop, card.Spotlight);
            Assert.IsFalse(coach.IsFinished);

            coach.Skip();
            Assert.IsFalse(coach.IsFinished);

            CoachSignals loop = Visible();
            loop.LoopEngaged = true;
            coach.Observe(loop);
            Assert.IsTrue(coach.IsFinished);

            FirstNightCoach already = new FirstNightCoach(CoachLesson.Loop);
            CoachSignals set = Visible();
            set.LoopEngaged = true;
            already.Observe(set);
            Assert.IsTrue(already.TryGetCard(out card));
            Assert.IsFalse(card.RequiresAction);
            StringAssert.Contains("already", card.Body);
            set.Acknowledged = true;
            already.Observe(set);
            Assert.IsTrue(already.IsFinished);
        }

        [Test]
        public void CueLesson_OneCard_AdvancesOnlyWhenCueArmed()
        {
            FirstNightCoach coach = new FirstNightCoach(CoachLesson.Cue);
            CoachCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Cue, card.Spotlight);
            Assert.AreEqual(1, card.Number);
            Assert.AreEqual(1, card.Count);
            Assert.IsTrue(card.RequiresAction);
            StringAssert.Contains("waiting deck", card.Body);

            coach.Observe(Visible());
            CoachSignals ack = Visible();
            ack.Acknowledged = true;
            ack.LoopEngaged = true;
            ack.HardCut = true;
            coach.Observe(ack);
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Cue, card.Spotlight);
            Assert.IsFalse(coach.IsFinished);

            coach.Skip();
            Assert.IsFalse(coach.IsFinished);

            CoachSignals armed = Visible();
            armed.CueArmed = true;
            coach.Observe(armed);
            Assert.IsTrue(coach.IsFinished);
        }

        [Test]
        public void HardCutLesson_OneCard_AdvancesOnlyWhenHardCut()
        {
            FirstNightCoach coach = new FirstNightCoach(CoachLesson.HardCut);
            CoachCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.HardCut, card.Spotlight);
            Assert.AreEqual(1, card.Number);
            Assert.AreEqual(1, card.Count);
            Assert.IsTrue(card.RequiresAction);
            StringAssert.Contains("crossfader", card.Body);

            coach.Observe(Visible());
            CoachSignals ack = Visible();
            ack.Acknowledged = true;
            ack.CueArmed = true;
            ack.LoopEngaged = true;
            coach.Observe(ack);
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.HardCut, card.Spotlight);
            Assert.IsFalse(coach.IsFinished);

            coach.Skip();
            Assert.IsFalse(coach.IsFinished);

            CoachSignals cut = Visible();
            cut.HardCut = true;
            coach.Observe(cut);
            Assert.IsTrue(coach.IsFinished);
        }

        [Test]
        public void TryNextLesson_PicksTheEarliestUnfinishedOwnedLayer()
        {
            DeckKit filterKit = DeckKit.For(DeckCatalog.FilterId);
            CoachLesson lesson;
            Assert.IsTrue(FirstNightCoach.TryNextLesson(
                filterKit,
                true,
                false,
                false,
                false,
                false,
                false,
                out lesson));
            Assert.AreEqual(CoachLesson.Starter, lesson);

            DeckKit filterAndStems = DeckKit.Union(
                DeckKit.For(DeckCatalog.FilterId),
                DeckKit.For(DeckCatalog.StemsId));
            Assert.IsTrue(FirstNightCoach.TryNextLesson(
                filterAndStems,
                false,
                false,
                false,
                false,
                false,
                false,
                out lesson));
            Assert.AreEqual(CoachLesson.Filter, lesson);

            Assert.IsTrue(FirstNightCoach.TryNextLesson(
                filterAndStems,
                false,
                true,
                false,
                false,
                false,
                false,
                out lesson));
            Assert.AreEqual(CoachLesson.Stems, lesson);

            Assert.IsFalse(FirstNightCoach.TryNextLesson(
                filterAndStems,
                false,
                true,
                true,
                false,
                false,
                false,
                out lesson));
            Assert.AreEqual(CoachLesson.Starter, lesson);

            DeckKit hardOnly = DeckKit.For(DeckCatalog.HardCutId);
            Assert.IsTrue(FirstNightCoach.TryNextLesson(
                hardOnly,
                false,
                false,
                false,
                false,
                false,
                false,
                out lesson));
            Assert.AreEqual(CoachLesson.HardCut, lesson);

            DeckKit empty = default(DeckKit);
            Assert.IsFalse(FirstNightCoach.TryNextLesson(
                empty,
                false,
                false,
                false,
                false,
                false,
                false,
                out lesson));
            Assert.AreEqual(CoachLesson.Starter, lesson);

            DeckKit late = DeckKit.Union(
                DeckKit.Union(DeckKit.For(DeckCatalog.LoopId), DeckKit.For(DeckCatalog.CueId)),
                DeckKit.For(DeckCatalog.HardCutId));
            Assert.IsTrue(FirstNightCoach.TryNextLesson(
                late,
                false,
                false,
                false,
                true,
                false,
                false,
                out lesson));
            Assert.AreEqual(CoachLesson.Cue, lesson);
        }

        private static void AckUntil(FirstNightCoach coach, CoachSpotlight spotlight)
        {
            for (int guard = 0; guard < 12; guard++)
            {
                CoachCard card;
                if (!coach.TryGetCard(out card))
                    Assert.Fail("lesson ended before " + spotlight);
                if (card.Spotlight == spotlight)
                    return;
                AdvancePast(coach, card.Spotlight);
            }

            Assert.Fail("did not reach " + spotlight);
        }

        private static void AdvancePast(FirstNightCoach coach, CoachSpotlight spotlight)
        {
            coach.Observe(Visible());
            if (spotlight == CoachSpotlight.Pause)
            {
                CoachSignals paused = Visible();
                paused.Paused = true;
                coach.Observe(paused);
                coach.Observe(Visible());
                return;
            }

            if (spotlight == CoachSpotlight.Crossfader)
            {
                CoachSignals moved = Visible();
                moved.Crossfader = 0.5f;
                coach.Observe(moved);
                return;
            }

            CoachSignals done = Visible();
            switch (spotlight)
            {
                case CoachSpotlight.StartSet:
                    done.PreClub = false;
                    done.Performing = true;
                    break;
                case CoachSpotlight.Crate:
                    done.CratePicked = true;
                    break;
                case CoachSpotlight.DeckAStart:
                    done.DeckALive = true;
                    break;
                case CoachSpotlight.DeckBStart:
                    done.DeckBLive = true;
                    break;
                case CoachSpotlight.Bass:
                    done.BassKilled = true;
                    break;
                case CoachSpotlight.Filter:
                case CoachSpotlight.Stems:
                    done.MixMoved = true;
                    break;
                case CoachSpotlight.Loop:
                    done.LoopEngaged = true;
                    break;
                case CoachSpotlight.Cue:
                    done.CueArmed = true;
                    break;
                case CoachSpotlight.HardCut:
                    done.HardCut = true;
                    break;
                default:
                    done.Acknowledged = true;
                    break;
            }

            coach.Observe(done);
        }

        private static CoachSignals Visible()
        {
            return new CoachSignals
            {
                InBooth = true,
                SpotlightVisible = true,
                PreClub = true
            };
        }
    }
}
