using DeckRogue.Core.Scoring;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    public sealed class CrowdLadderTests
    {
        [Test]
        public void Rungs_ReadOneThreeSixFifteenTwentyOne()
        {
            CrowdLadder ladder = new CrowdLadder();
            int[] expect = { 1, 3, 6, 15, 21 };

            Assert.AreEqual(0, ladder.Rung);
            Assert.AreEqual(1, ladder.Heads);
            for (int rung = 0; rung < expect.Length; rung++)
            {
                Assert.AreEqual(rung, ladder.Rung);
                Assert.AreEqual(expect[rung], ladder.Heads);
                if (rung < expect.Length - 1)
                    ladder.Apply(1);
            }
        }

        [Test]
        public void FiveRises_ReachTwentyOne_SixthStays()
        {
            CrowdLadder ladder = new CrowdLadder();
            ladder.Reset();

            for (int i = 0; i < 5; i++)
                ladder.Apply(1);

            Assert.AreEqual(4, ladder.Rung);
            Assert.AreEqual(21, ladder.Heads);

            ladder.Apply(1);
            Assert.AreEqual(4, ladder.Rung);
            Assert.AreEqual(21, ladder.Heads);
        }

        [Test]
        public void RetreatFromTwentyOne_StepsFifteenThenSixThenThreeThenOne()
        {
            CrowdLadder ladder = FullFloor();

            ladder.Apply(-1);
            Assert.AreEqual(15, ladder.Heads);
            Assert.AreNotEqual(3, ladder.Heads);
            Assert.AreNotEqual(4, ladder.Heads);
            Assert.AreNotEqual(8, ladder.Heads);

            ladder.Apply(-1);
            Assert.AreEqual(6, ladder.Heads);
            ladder.Apply(-1);
            Assert.AreEqual(3, ladder.Heads);
            ladder.Apply(-1);
            Assert.AreEqual(1, ladder.Heads);
            Assert.AreEqual(0, ladder.Rung);

            ladder.Apply(-1);
            Assert.AreEqual(0, ladder.Rung);
            Assert.AreEqual(1, ladder.Heads);
        }

        [Test]
        public void ApplyZero_Holds()
        {
            CrowdLadder floor = new CrowdLadder();
            floor.Apply(0);
            Assert.AreEqual(0, floor.Rung);
            Assert.AreEqual(1, floor.Heads);

            CrowdLadder mid = new CrowdLadder();
            mid.Apply(1);
            mid.Apply(1);
            Assert.AreEqual(2, mid.Rung);
            Assert.AreEqual(6, mid.Heads);

            mid.Apply(0);
            Assert.AreEqual(2, mid.Rung);
            Assert.AreEqual(6, mid.Heads);

            CrowdLadder full = FullFloor();
            full.Apply(0);
            Assert.AreEqual(4, full.Rung);
            Assert.AreEqual(21, full.Heads);
        }

        [Test]
        public void Reset_ReturnsToTheFirstRung()
        {
            CrowdLadder ladder = FullFloor();
            ladder.Reset();
            Assert.AreEqual(0, ladder.Rung);
            Assert.AreEqual(1, ladder.Heads);
        }

        private static CrowdLadder FullFloor()
        {
            CrowdLadder ladder = new CrowdLadder();
            for (int i = 0; i < 5; i++)
                ladder.Apply(1);
            return ladder;
        }
    }
}
