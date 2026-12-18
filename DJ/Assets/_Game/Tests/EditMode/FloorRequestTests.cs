using DeckRogue.Core.Time;
using DeckRogue.Core.Music;
using DeckRogue.Core.Run;
using DeckRogue.Core.Scoring;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    [TestFixture]
    public sealed class FloorRequestTests
    {
        private readonly MusicClock _clock = new MusicClock(new ManualTimeProvider(), 120d, 0d, 0d);
        private void Step(FloorRequests call, double t, bool both, double lowA, double lowB, bool silent = false)
        {
            double ga = silent ? 0d : (both ? 0.707d : 1d);
            double gb = both && !silent ? 0.707d : 0d;
            call.Hear(new MixSnapshot(t, false, true, both, ga, gb, lowA * ga, lowB * gb,
                "track_afterhours", "track_city_static", true), _clock.GetPosition(t), _clock.BarDuration);
        }

        [Test]
        public void SpaceTwoSeparatedOneBarBreaksAtDifferentPhrasePlacesAnswerOnStarter()
        {
            var c = new FloorRequests(); c.Open(CampaignClubIds.DreamLounge, 4, false, 11);
            for (int i = 0; i <= 33; i++)
            {
                double t = i / 4d;
                Step(c, t, false, (t <= 2d || t >= 6d) ? 0d : 1d, 0d);
            }
            Assert.AreEqual(1, c.Answers); Assert.IsFalse(c.Active);
        }

        [Test]
        public void PreparingACompletelySilentDeckIsNotAnAudibleBreak_NorIsSuspendingForThreeBars()
        {
            var c = new FloorRequests(); c.Open(CampaignClubIds.DreamLounge, 4, false, 11);
            for (int i = 0; i < 80; i++) Step(c, i / 4d, true, 0, 0, silent: true);
            Step(c, 21d, false, 0, 0);
            c.Suspend();
            Step(c, 200d, false, 0, 0);
            Assert.AreEqual(0, c.ProgressBars); Assert.IsTrue(c.Active);
        }

        [Test]
        public void WeaveHearsTwoDeliberateSubHandoffsThroughAOneFrameGap_NotASimultaneousKeyChord()
        {
            var c = new FloorRequests(); c.Open(CampaignClubIds.ChromePier, 5, false, 9);
            for (int i = 0; i <= 34; i++)
            {
                double t = i / 4d;
                bool first = t <= 1.75d, second = t >= 6d && t <= 7.75d;
                double local = second ? t - 6d : t;
                bool blend = first || second;
                double a = blend && local >= 0.75d ? 0d : 1d;
                double b = blend && local >= 1.0d ? 1d : 0d;
                Step(c, t, blend, a, b);
            }
            Assert.AreEqual(1, c.Answers); Assert.IsFalse(c.Active);
        }

        [Test]
        public void HoldNeedsChangeInsideLongLead_AndLateRoomChangesItsNextCall()
        {
            var c = new FloorRequests(); c.Open(CampaignClubIds.RoofRelay, 9, false, 5);
            for (int i = 0; i < 80; i++) Step(c, i / 4d, false, 1, 0);
            Assert.AreEqual(0, c.Answers, "A long, completely unchanged loop is not a hold-and-release.");
            for (int i = 80; i <= 84; i++) Step(c, i / 4d, false, 0, 0);
            Step(c, 21.25d, false, 1, 0);
            Assert.AreEqual(1, c.Answers); Assert.AreNotEqual(FloorRequests.Ask.Hold, c.Current);
            var restored = new FloorRequests(); restored.Open(CampaignClubIds.RoofRelay, 9, false, 5);
            restored.Restore(c.Capture(), false);
            Assert.AreEqual(1, restored.Answers);
            Assert.AreEqual(c.Current, restored.Current);
        }
    }
}
