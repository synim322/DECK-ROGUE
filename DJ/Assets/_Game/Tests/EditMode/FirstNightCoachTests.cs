using DeckRogue.Core;
using DeckRogue.Core.Meta;
using DeckRogue.Core.Run;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    public sealed class FirstNightCoachTests
    {
        [SetUp]
        public void English()
        {
            Locale.Set(Locale.English);
        }

        [Test]
        public void Story_HoldsTheLesson()
        {
            FirstNightCoach coach = new FirstNightCoach();
            CoachSignals signals = Visible();
            signals.StoryOpen = true;
            signals.Listened = true;
            signals.Performing = true;
            signals.PreClub = false;

            coach.Observe(signals);
            coach.Observe(signals);

            CoachCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.DeckAStart, card.Spotlight);
            Assert.IsFalse(coach.IsFinished);
        }

        [Test]
        public void AlreadyDone_StaysUntilDismissed()
        {
            FirstNightCoach coach = new FirstNightCoach();
            CoachSignals listened = Visible();
            listened.Listened = true;
            coach.Observe(listened);

            CoachCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.DeckAStart, card.Spotlight);
            Assert.IsFalse(card.RequiresAction);
            Assert.AreEqual("The first record is already playing. All of it.", card.Body);

            coach.Observe(listened);
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.DeckAStart, card.Spotlight);

            listened.Acknowledged = true;
            coach.Observe(listened);
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Crate, card.Spotlight);
        }

        [Test]
        public void Listen_ClosesOnListened_NotOnDeckALive()
        {
            FirstNightCoach coach = new FirstNightCoach();
            coach.Observe(Visible());

            CoachSignals live = Visible();
            live.DeckALive = true;
            live.Acknowledged = true;
            coach.Observe(live);

            CoachCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.DeckAStart, card.Spotlight);
            Assert.IsTrue(card.RequiresAction);
            Assert.IsFalse(coach.IsFinished);

            CoachSignals listened = Visible();
            listened.Listened = true;
            coach.Observe(listened);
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
            parked.DeckBLive = true;
            coach.Observe(parked);
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Crossfader, card.Spotlight);

            parked.DeckBHeard = true;
            coach.Observe(parked);
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Bass, card.Spotlight);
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
            Assert.AreEqual(CoachSpotlight.DeckAStart, card.Spotlight);

            coach.Observe(hidden);
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Crate, card.Spotlight);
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

            for (int step = 0; step < 5; step++)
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
            Assert.AreEqual(CoachSpotlight.DeckAStart, card.Spotlight);
            Assert.IsTrue(card.RequiresAction);
        }

        [Test]
        public void Acknowledge_WalksEverySpotlight()
        {
            FirstNightCoach coach = new FirstNightCoach();
            CoachSpotlight[] order =
            {
                CoachSpotlight.DeckAStart,
                CoachSpotlight.Crate,
                CoachSpotlight.DeckBStart,
                CoachSpotlight.Crossfader,
                CoachSpotlight.Bass
            };
            string[] titles =
            {
                "Listen",
                "Pick the second",
                "Start B",
                "Bring it in",
                "One low end"
            };
            string[] bodies =
            {
                "The first record is already playing. All of it.",
                "Tap the chip. It lands on B.",
                "Press START.",
                "Slide the fader slowly. Listen for B entering the blend.",
                "Two lows fight. Press BASS on the one leaving."
            };

            for (int i = 0; i < order.Length; i++)
            {
                CoachCard card;
                Assert.IsTrue(coach.TryGetCard(out card), "before show " + i);
                Assert.AreEqual(order[i], card.Spotlight);
                Assert.AreEqual(titles[i], card.Title);
                Assert.AreEqual(bodies[i], card.Body);
                Assert.IsTrue(card.RequiresAction);
                Assert.AreEqual(i + 1, card.Number);
                Assert.AreEqual(order.Length, card.Count);
                AdvancePast(coach, order[i]);
            }

            Assert.IsTrue(coach.IsFinished);
        }

        [Test]
        public void Starter_OmitsLayersAndRemovedCards()
        {
            FirstNightCoach coach = new FirstNightCoach();
            string[] banned = { "clears", "hype", "хайп" };
            int seen = 0;

            for (int guard = 0; guard < 8 && !coach.IsFinished; guard++)
            {
                CoachCard card;
                Assert.IsTrue(coach.TryGetCard(out card));
                Assert.AreNotEqual(CoachSpotlight.Filter, card.Spotlight);
                Assert.AreNotEqual(CoachSpotlight.Stems, card.Spotlight);
                Assert.AreNotEqual(CoachSpotlight.Loop, card.Spotlight);
                Assert.AreNotEqual(CoachSpotlight.Cue, card.Spotlight);
                Assert.AreNotEqual(CoachSpotlight.HardCut, card.Spotlight);
                Assert.AreNotEqual(CoachSpotlight.Hype, card.Spotlight);
                Assert.AreNotEqual(CoachSpotlight.Pause, card.Spotlight);
                Assert.AreNotEqual(CoachSpotlight.StartSet, card.Spotlight);
                string blob = (card.Title + "\n" + card.Body).ToLowerInvariant();
                for (int b = 0; b < banned.Length; b++)
                    Assert.IsFalse(blob.Contains(banned[b]), card.Spotlight + " contains " + banned[b]);
                seen++;
                AdvancePast(coach, card.Spotlight);
            }

            Assert.AreEqual(5, seen);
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
            Assert.AreEqual(CoachSpotlight.DeckAStart, card.Spotlight);
            Assert.IsTrue(card.RequiresAction);
            Assert.IsFalse(coach.IsFinished);
        }

        [Test]
        public void FilterLesson_AdvancesOnFilterMoved_NotOnStemsMovedOrAcknowledged()
        {
            FirstNightCoach coach = new FirstNightCoach(CoachLesson.Filter);
            CoachCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Filter, card.Spotlight);
            Assert.AreEqual(1, card.Number);
            Assert.AreEqual(1, card.Count);
            Assert.IsTrue(card.RequiresAction);
            StringAssert.Contains("A audible", card.Body);
            StringAssert.Contains("drag FILTER", card.Body);
            Assert.AreEqual("Roll the filter", card.Title);

            coach.Observe(Visible());
            CoachSignals ack = Visible();
            ack.Acknowledged = true;
            coach.Observe(ack);
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Filter, card.Spotlight);
            Assert.IsFalse(coach.IsFinished);

            CoachSignals stems = Visible();
            stems.StemsMoved = true;
            stems.LoopEngaged = true;
            stems.CueArmed = true;
            stems.HardCut = true;
            stems.BassKilled = true;
            coach.Observe(stems);
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Filter, card.Spotlight);
            Assert.IsFalse(coach.IsFinished);

            CoachSignals moved = Visible();
            moved.FilterMoved = true;
            coach.Observe(moved);
            Assert.IsTrue(coach.IsFinished);
        }

        [Test]
        public void StemsLesson_AdvancesOnStemsMoved_NotOnFilterMovedOrLoop()
        {
            FirstNightCoach coach = new FirstNightCoach(CoachLesson.Stems);
            CoachCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Stems, card.Spotlight);
            Assert.AreEqual(1, card.Number);
            Assert.AreEqual(1, card.Count);
            Assert.IsTrue(card.RequiresAction);
            StringAssert.Contains("A audible", card.Body);
            StringAssert.Contains("lower PERC", card.Body);

            coach.Observe(Visible());
            CoachSignals ack = Visible();
            ack.Acknowledged = true;
            coach.Observe(ack);
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.AreEqual(CoachSpotlight.Stems, card.Spotlight);
            Assert.IsFalse(coach.IsFinished);

            CoachSignals filterOnly = Visible();
            filterOnly.FilterMoved = true;
            filterOnly.CueArmed = true;
            filterOnly.HardCut = true;
            filterOnly.BassKilled = true;
            coach.Observe(filterOnly);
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
            moved.StemsMoved = true;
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
            StringAssert.Contains("1/2/4-bar repeat", card.Body);
            StringAssert.Contains("At 8 bars the full phrase plays", card.Body);

            coach.Observe(Visible());
            CoachSignals ack = Visible();
            ack.Acknowledged = true;
            ack.FilterMoved = true;
            ack.StemsMoved = true;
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
            Assert.AreEqual("LOOP is already set.", card.Body);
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
            StringAssert.Contains("quiet deck", card.Body);
            StringAssert.Contains("next bar", card.Body);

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
            StringAssert.Contains("other deck", card.Body);
            StringAssert.Contains("first beat of a phrase", card.Body);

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
        public void AlreadyLines_WaitForDismiss()
        {
            string[] already =
            {
                "The first record is already playing. All of it.",
                "A second record is already on B.",
                "Deck B is already queued or on the air.",
                "Deck B is already what you hear.",
                "Bass is already muted on a deck."
            };
            CoachSpotlight[] order =
            {
                CoachSpotlight.DeckAStart,
                CoachSpotlight.Crate,
                CoachSpotlight.DeckBStart,
                CoachSpotlight.Crossfader,
                CoachSpotlight.Bass
            };

            for (int i = 0; i < order.Length; i++)
            {
                FirstNightCoach coach = new FirstNightCoach();
                for (int prev = 0; prev < i; prev++)
                    AdvancePast(coach, order[prev]);

                CoachSignals done = Satisfied(order[i]);
                coach.Observe(done);

                CoachCard card;
                Assert.IsTrue(coach.TryGetCard(out card), order[i].ToString());
                Assert.AreEqual(order[i], card.Spotlight);
                Assert.IsFalse(card.RequiresAction);
                Assert.AreEqual(already[i], card.Body);

                coach.Observe(done);
                Assert.IsTrue(coach.TryGetCard(out card));
                Assert.AreEqual(order[i], card.Spotlight);

                done.Acknowledged = true;
                coach.Observe(done);
                if (i + 1 < order.Length)
                {
                    Assert.IsTrue(coach.TryGetCard(out card));
                    Assert.AreEqual(order[i + 1], card.Spotlight);
                }
                else
                    Assert.IsTrue(coach.IsFinished);
            }
        }

        [Test]
        public void LayerAlready_ShowsTheShortLineUntilDismissed()
        {
            AssertLayerAlready(CoachLesson.Filter, "FILTER already moved.");
            AssertLayerAlready(CoachLesson.Stems, "A stem already moved.");
            AssertLayerAlready(CoachLesson.Loop, "LOOP is already set.");
            AssertLayerAlready(CoachLesson.Cue, "CUE is already set.");
            AssertLayerAlready(CoachLesson.HardCut, "CUT already threw the crossfader.");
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

        private static void AssertLayerAlready(CoachLesson lesson, string already)
        {
            FirstNightCoach coach = new FirstNightCoach(lesson);
            CoachSignals signals = Visible();
            if (lesson == CoachLesson.Filter)
                signals.FilterMoved = true;
            else if (lesson == CoachLesson.Stems)
                signals.StemsMoved = true;
            else if (lesson == CoachLesson.Loop)
                signals.LoopEngaged = true;
            else if (lesson == CoachLesson.Cue)
                signals.CueArmed = true;
            else if (lesson == CoachLesson.HardCut)
                signals.HardCut = true;

            coach.Observe(signals);
            CoachCard card;
            Assert.IsTrue(coach.TryGetCard(out card));
            Assert.IsFalse(card.RequiresAction);
            Assert.AreEqual(already, card.Body);
            StringAssert.Contains("already", card.Body);

            coach.Observe(signals);
            Assert.IsFalse(coach.IsFinished);
            signals.Acknowledged = true;
            coach.Observe(signals);
            Assert.IsTrue(coach.IsFinished);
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

            coach.Observe(Satisfied(spotlight));
        }

        private static CoachSignals Satisfied(CoachSpotlight spotlight)
        {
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
                    done.Listened = true;
                    break;
                case CoachSpotlight.DeckBStart:
                    done.DeckBLive = true;
                    break;
                case CoachSpotlight.Crossfader:
                    done.DeckBHeard = true;
                    break;
                case CoachSpotlight.Bass:
                    done.BassKilled = true;
                    break;
                case CoachSpotlight.Filter:
                    done.FilterMoved = true;
                    break;
                case CoachSpotlight.Stems:
                    done.StemsMoved = true;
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

            return done;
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
