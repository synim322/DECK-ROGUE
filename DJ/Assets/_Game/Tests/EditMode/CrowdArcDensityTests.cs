using DeckRogue.Core.Scoring;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    public sealed class CrowdArcDensityTests
    {
        [Test]
        public void HeadsForRung_IsOneThreeSixFifteenTwentyOne()
        {
            int[] expect = { 1, 3, 6, 15, 21 };

            Assert.AreEqual(5, CrowdArcDensity.RungCount);
            Assert.AreEqual(expect.Length, CrowdArcDensity.HeadsByRung.Length);
            for (int rung = 0; rung < expect.Length; rung++)
            {
                Assert.AreEqual(expect[rung], CrowdArcDensity.HeadsByRung[rung]);
                Assert.AreEqual(expect[rung], CrowdArcDensity.HeadsForRung(rung));
            }
        }

        [Test]
        public void HeadsForRung_ClampsBelowZeroToOne_AndAboveFourToTwentyOne()
        {
            Assert.AreEqual(1, CrowdArcDensity.HeadsForRung(-1));
            Assert.AreEqual(1, CrowdArcDensity.HeadsForRung(int.MinValue));
            Assert.AreEqual(21, CrowdArcDensity.HeadsForRung(5));
            Assert.AreEqual(21, CrowdArcDensity.HeadsForRung(int.MaxValue));
        }

        [Test]
        public void Step_ClimbsOne_DropsOne_OrHolds_AndDoesNotJump()
        {
            Assert.AreEqual(1, CrowdArcDensity.Step(0, 1));
            Assert.AreEqual(1, CrowdArcDensity.Step(0, 6));
            Assert.AreEqual(4, CrowdArcDensity.Step(4, 1));
            Assert.AreEqual(4, CrowdArcDensity.Step(int.MaxValue, 1));

            Assert.AreEqual(3, CrowdArcDensity.Step(4, -1));
            Assert.AreEqual(3, CrowdArcDensity.Step(4, -15));
            Assert.AreEqual(0, CrowdArcDensity.Step(0, -1));
            Assert.AreEqual(0, CrowdArcDensity.Step(int.MinValue, -1));

            Assert.AreEqual(2, CrowdArcDensity.Step(2, 0));
            Assert.AreEqual(0, CrowdArcDensity.Step(-3, 0));
            Assert.AreEqual(4, CrowdArcDensity.Step(9, 0));
        }

        [Test]
        public void RetreatFromFullFloor_IsFifteenHeads_NotThreeFourOrEight()
        {
            int rung = CrowdArcDensity.Step(4, -1);
            int heads = CrowdArcDensity.HeadsForRung(rung);

            Assert.AreEqual(3, rung);
            Assert.AreEqual(15, heads);
            Assert.AreNotEqual(3, heads);
            Assert.AreNotEqual(4, heads);
            Assert.AreNotEqual(8, heads);
        }
    }
}
