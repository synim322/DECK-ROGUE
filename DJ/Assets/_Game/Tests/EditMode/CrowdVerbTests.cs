using DeckRogue.Core.Scoring;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    public sealed class CrowdVerbTests
    {
        // Sum of char codes modulo 6. 'a'..'f' are 97..102, so the remainders are 1,2,3,4,5,0.
        private static readonly string[] Ids = { "f", "a", "b", "c", "d", "e" };

        private static readonly CrowdVerb[] Verbs =
        {
            CrowdVerb.Dance,
            CrowdVerb.Hang,
            CrowdVerb.Stand,
            CrowdVerb.Spin,
            CrowdVerb.Step,
            CrowdVerb.Sway
        };

        [Test]
        public void For_EmptyOrNullIsDance()
        {
            Assert.AreEqual(CrowdVerb.Dance, CrowdVerbMap.For(null));
            Assert.AreEqual(CrowdVerb.Dance, CrowdVerbMap.For(""));
        }

        [Test]
        public void For_SameIdStaysOnTheSameVerb()
        {
            Assert.AreEqual(CrowdVerbMap.For("neon"), CrowdVerbMap.For("neon"));
            for (int i = 0; i < Ids.Length; i++)
                Assert.AreEqual(CrowdVerbMap.For(Ids[i]), CrowdVerbMap.For(Ids[i]));
        }

        [Test]
        public void For_SixShortIdsCoverAllVerbs()
        {
            bool[] seen = new bool[6];
            for (int i = 0; i < Ids.Length; i++)
            {
                CrowdVerb verb = CrowdVerbMap.For(Ids[i]);
                Assert.AreEqual(Verbs[i], verb, Ids[i]);
                seen[(int)verb] = true;
            }

            for (int i = 0; i < seen.Length; i++)
                Assert.IsTrue(seen[i], ((CrowdVerb)i).ToString());
        }

        [Test]
        public void Sample_SixVerbsDifferOnTheDownbeat()
        {
            CrowdVerbPose[] poses = new CrowdVerbPose[6];
            for (int i = 0; i < poses.Length; i++)
            {
                poses[i] = CrowdVerbPoses.Sample((CrowdVerb)i, 0, true, false);
                AssertDrawable(poses[i]);
            }

            for (int i = 0; i < poses.Length; i++)
            {
                for (int j = i + 1; j < poses.Length; j++)
                    Assert.IsFalse(Same(poses[i], poses[j]), i + " vs " + j);
            }
        }

        [Test]
        public void Sample_DanceBeatZeroDiffersFromBeatTwo()
        {
            CrowdVerbPose downbeat = CrowdVerbPoses.Sample(CrowdVerb.Dance, 0, true, false);
            CrowdVerbPose backbeat = CrowdVerbPoses.Sample(CrowdVerb.Dance, 2, true, false);
            Assert.IsFalse(Same(downbeat, backbeat));
        }

        [Test]
        public void Sample_ReducedFlashingKeepsTheDance()
        {
            CrowdVerbPose beat0 = CrowdVerbPoses.Sample(CrowdVerb.Dance, 0, true, false);
            CrowdVerbPose beat2 = CrowdVerbPoses.Sample(CrowdVerb.Dance, 2, true, false);
            CrowdVerbPose quiet0 = CrowdVerbPoses.Sample(CrowdVerb.Dance, 0, true, true);
            CrowdVerbPose quiet2 = CrowdVerbPoses.Sample(CrowdVerb.Dance, 2, true, true);

            Assert.IsTrue(Same(beat0, quiet0));
            Assert.IsTrue(Same(beat2, quiet2));
            Assert.IsFalse(Same(quiet0, quiet2));
            if (!Still(beat0))
                Assert.IsFalse(Still(quiet0));
            if (!Still(beat2))
                Assert.IsFalse(Still(quiet2));
        }

        [Test]
        public void Sample_BassOffHoldsASmallerPose()
        {
            for (int i = 0; i < 6; i++)
            {
                CrowdVerb verb = (CrowdVerb)i;
                CrowdVerbPose on = CrowdVerbPoses.Sample(verb, 0, true, false);
                CrowdVerbPose off = CrowdVerbPoses.Sample(verb, 0, false, false);

                int onTravel = Abs(on.HeadDy) + Abs(on.ArmDy);
                int offTravel = Abs(off.HeadDy) + Abs(off.ArmDy);
                Assert.Less(offTravel, onTravel, verb.ToString());
                Assert.AreEqual(Sign(on.Lean), Sign(off.Lean), verb.ToString());
                Assert.AreEqual(on.Knee, off.Knee, verb.ToString());
                AssertDrawable(on);
                AssertDrawable(off);
            }
        }

        [Test]
        public void Sample_BeatOutsideZeroToThreeClamps()
        {
            for (int i = 0; i < 6; i++)
            {
                CrowdVerb verb = (CrowdVerb)i;
                Assert.IsTrue(Same(
                    CrowdVerbPoses.Sample(verb, -1, true, false),
                    CrowdVerbPoses.Sample(verb, 0, true, false)));
                Assert.IsTrue(Same(
                    CrowdVerbPoses.Sample(verb, 4, true, false),
                    CrowdVerbPoses.Sample(verb, 3, true, false)));
                Assert.IsTrue(Same(
                    CrowdVerbPoses.Sample(verb, int.MinValue, false, true),
                    CrowdVerbPoses.Sample(verb, 0, false, true)));
                Assert.IsTrue(Same(
                    CrowdVerbPoses.Sample(verb, int.MaxValue, true, true),
                    CrowdVerbPoses.Sample(verb, 3, true, true)));
            }
        }

        private static void AssertDrawable(CrowdVerbPose pose)
        {
            Assert.GreaterOrEqual(pose.HeadDy, -6);
            Assert.LessOrEqual(pose.HeadDy, 6);
            Assert.GreaterOrEqual(pose.ArmDy, -6);
            Assert.LessOrEqual(pose.ArmDy, 6);
            Assert.GreaterOrEqual(pose.Lean, -1);
            Assert.LessOrEqual(pose.Lean, 1);
            Assert.GreaterOrEqual(pose.Knee, 0);
            Assert.LessOrEqual(pose.Knee, 1);
        }

        private static bool Same(CrowdVerbPose a, CrowdVerbPose b)
        {
            return a.HeadDy == b.HeadDy
                && a.ArmDy == b.ArmDy
                && a.Lean == b.Lean
                && a.Knee == b.Knee;
        }

        private static bool Still(CrowdVerbPose pose)
        {
            return pose.HeadDy == 0 && pose.ArmDy == 0 && pose.Lean == 0 && pose.Knee == 0;
        }

        private static int Abs(int value)
        {
            return value < 0 ? -value : value;
        }

        private static int Sign(int value)
        {
            if (value < 0)
                return -1;
            if (value > 0)
                return 1;
            return 0;
        }
    }
}
