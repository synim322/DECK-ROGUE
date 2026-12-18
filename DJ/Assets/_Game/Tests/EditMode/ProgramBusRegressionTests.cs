using DeckRogue.Core.Music;
using DeckRogue.Core.Scoring;
using DeckRogue.Core.Time;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    // Listener contracts: real program output matters, and an exhausted move must
    // not make the room look more excited when scoring says the opposite.
    public sealed class ProgramBusRegressionTests
    {
        [TestCase(true)]
        [TestCase(false)]
        public void CueingAFullyMutedStemBusDoesNotEarnAPhraseStart(bool otherDeckAudible)
        {
            var judge = CampaignJudge();
            // Crossfader centred, both transports running. B's bass kill is on and
            // PERC and MUSIC are at zero. Its perfectly timed start makes no sound.
            var s = new MixSnapshot(0d, false, true, true, 0.7d, 0.7d,
                otherDeckAudible ? 0.7d : 0d, 0d, "track_neon_pulse", "track_bass_reactor", true,
                0d, 0d, otherDeckAudible ? 1d : 0d, 0d, otherDeckAudible ? 1d : 0d, 0d,
                8, 8, false, true, 1d, 1d);
            var result = new ScoreChange[24];
            int n = judge.Observe(s, result);
            for (int i = 0; i < n; i++)
                Assert.IsFalse(result[i].Kind == ScoreKind.PhraseStart && result[i].HypeDelta > 0d,
                    "A silent deck must not earn an audible launch bonus");
        }

        [Test]
        public void WornRecordMoveDoesNotRaiseHallCheer()
        {
            var judge = CampaignJudge();
            int cheer = 0;
            for (int i = 0; i < 3; i++)
            {
                var s = new MixSnapshot(i*8d, false, true, false, 1d, 0d, 1d, 0d,
                    "track_neon_pulse", "track_afterhours", true);
                Assert.IsTrue(judge.ApplyEvent(ScoreEvent.Drop(i*4), s, out ScoreChange change));
                if (i == 2)
                {
                    Assert.AreEqual(FloorResponse.Voice.Worn, change.Response);
                    Assert.AreEqual(0d, change.HypeDelta);
                    Assert.LessOrEqual(judge.CheerIntensity, cheer,
                        "A zero-value worn gesture must not increase the persistent hall cheer");
                }
                cheer = judge.CheerIntensity;
            }
        }

        private static SetJudge CampaignJudge()
        {
            var judge = new SetJudge(new MusicClock(new ManualTimeProvider(), 120d, 0d, 0d));
            judge.BindFloor(5);
            return judge;
        }
    }
}
