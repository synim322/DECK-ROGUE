using DeckRogue.Core.Meta;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    public sealed class WalkRunTests
    {
        [Test]
        public void Nudge_ClampsToLanes_AndStopsWhenNotRunning()
        {
            WalkRun run = new WalkRun(1, 4);
            Assert.AreEqual(1, run.DjLane);
            Assert.AreEqual(1, run.DogLane);
            Assert.AreEqual(WalkRun.LaneCount, 3);

            run.NudgeDj(1);
            Assert.AreEqual(2, run.DjLane);
            run.NudgeDj(3);
            Assert.AreEqual(2, run.DjLane);
            run.NudgeDj(-5);
            Assert.AreEqual(0, run.DjLane);

            run.NudgeDog(-2);
            Assert.AreEqual(0, run.DogLane);
            run.NudgeDog(9);
            Assert.AreEqual(2, run.DogLane);

            run.Tick(0f);
            run.Tick(-1f);
            Assert.AreEqual(0f, run.Elapsed, 1e-5f);
            Assert.AreEqual(0, run.CopyHazards(null));

            run.Tick(WalkRun.DurationSeconds);
            Assert.IsTrue(run.Cleared);
            Assert.IsFalse(run.Crashed);
            Assert.IsFalse(run.Running);
            Assert.AreEqual(WalkRun.DurationSeconds, run.Elapsed, 1e-5f);

            run.NudgeDj(1);
            run.NudgeDog(-1);
            Assert.AreEqual(0, run.DjLane);
            Assert.AreEqual(2, run.DogLane);
        }

        [Test]
        public void DjHazard_CrashesOnItsLane_AndMissesAnother()
        {
            WalkRun crash = new WalkRun(1, 11, false);
            WalkRun miss = new WalkRun(1, 11, false);
            int lane;
            float distance;
            ApproachDjHazard(crash, out lane, out distance);
            int missLane;
            float missDistance;
            ApproachDjHazard(miss, out missLane, out missDistance);
            Assert.AreEqual(lane, missLane);
            Assert.AreEqual(distance, missDistance, 0.0001f);
            Assert.Greater(distance, 0.07f);

            NudgeTo(crash, WalkActor.Dj, lane);
            NudgeTo(miss, WalkActor.Dj, (lane + 1) % WalkRun.LaneCount);
            float dt = (distance - 0.05f) / crash.ScrollSpeed;
            crash.Tick(dt);
            miss.Tick(dt);

            Assert.IsTrue(crash.Crashed);
            Assert.IsFalse(crash.Cleared);
            Assert.IsFalse(crash.Running);

            Assert.IsFalse(miss.Crashed);
            Assert.IsTrue(miss.Running);
            Assert.IsFalse(miss.Cleared);
            Assert.AreNotEqual(lane, miss.DjLane);
        }

        [Test]
        public void DogHazard_DoesNotCrashTheDj()
        {
            for (int seed = 1; seed <= 24; seed++)
            {
                if (DogPassedThroughDj(seed))
                    return;
            }

            Assert.Fail("a dog hazard on the DJ lane crashed, or never lined up");
        }

        [Test]
        public void TickToDuration_WithNoOverlap_Clears()
        {
            WalkRun run = new WalkRun(1, 99);
            WalkHazard[] buffer = new WalkHazard[8];
            bool sawHazard = false;
            for (int i = 0; i < 700 && run.Running; i++)
            {
                Dodge(run);
                if (run.CopyHazards(buffer) > 0)
                    sawHazard = true;
                run.Tick(0.05f);
                Assert.IsFalse(run.Crashed);
            }

            Assert.IsTrue(sawHazard);
            Assert.IsTrue(run.Cleared);
            Assert.IsFalse(run.Crashed);
            Assert.IsFalse(run.Running);
            Assert.AreEqual(WalkRun.DurationSeconds, run.Elapsed, 1e-4f);
        }

        [Test]
        public void HigherLevel_ScrollsFaster_UntilTheCap()
        {
            WalkRun levelOne = new WalkRun(1, 0);
            WalkRun levelEight = new WalkRun(8, 0);
            WalkRun capped = new WalkRun(40, 0);
            WalkRun below = new WalkRun(0, 0);
            WalkRun negative = new WalkRun(-4, 0);

            Assert.AreEqual(0.42f, levelOne.ScrollSpeed, 1e-5f);
            Assert.Greater(levelEight.ScrollSpeed, levelOne.ScrollSpeed);
            Assert.AreEqual(1.05f, capped.ScrollSpeed, 1e-5f);
            Assert.AreEqual(levelOne.ScrollSpeed, below.ScrollSpeed, 1e-5f);
            Assert.AreEqual(levelOne.ScrollSpeed, negative.ScrollSpeed, 1e-5f);
        }

        [Test]
        public void SpareLeash_SurvivesDistanceThatHitsBare()
        {
            const int seed = 5;
            bool bareCrashed = LandDjHazardAtFiveHundredths(new WalkRun(1, seed, false));
            bool leashCrashed = LandDjHazardAtFiveHundredths(new WalkRun(1, seed, true));
            Assert.IsTrue(bareCrashed);
            Assert.IsFalse(leashCrashed);
        }

        [Test]
        public void SameSeed_ProducesTheSameFirstHazardLane()
        {
            Assert.AreEqual(FirstLane(0), FirstLane(0));
            Assert.AreEqual(FirstLane(42), FirstLane(42));
            Assert.AreEqual(FirstLane(-7), FirstLane(-7));
            int lane = FirstLane(1);
            Assert.GreaterOrEqual(lane, 0);
            Assert.Less(lane, WalkRun.LaneCount);
        }

        private static bool LandDjHazardAtFiveHundredths(WalkRun run)
        {
            int lane;
            float distance;
            ApproachDjHazard(run, out lane, out distance);
            NudgeTo(run, WalkActor.Dj, lane);
            float dt = (distance - 0.05f) / run.ScrollSpeed;
            run.Tick(dt);

            if (!run.Crashed)
            {
                WalkHazard[] buffer = new WalkHazard[8];
                int count = run.CopyHazards(buffer);
                int index = Find(buffer, count, WalkActor.Dj);
                Assert.GreaterOrEqual(index, 0);
                Assert.Greater(buffer[index].Distance, 0.045f);
                Assert.Less(buffer[index].Distance, 0.06f);
                Assert.IsTrue(run.Running);
            }

            return run.Crashed;
        }

        private static bool DogPassedThroughDj(int seed)
        {
            WalkRun run = new WalkRun(1, seed, false);
            WalkHazard[] buffer = new WalkHazard[8];
            bool overlapped = false;
            for (int i = 0; i < 900 && run.Running; i++)
            {
                int count = run.CopyHazards(buffer);
                int djIndex = Find(buffer, count, WalkActor.Dj);
                int dogIndex = Find(buffer, count, WalkActor.Dog);
                if (dogIndex >= 0)
                {
                    int dogLane = buffer[dogIndex].Lane;
                    bool blocked = djIndex >= 0 && buffer[djIndex].Lane == dogLane;
                    if (!blocked)
                        NudgeTo(run, WalkActor.Dj, dogLane);
                    else
                        NudgeTo(run, WalkActor.Dj, dogLane == 0 ? 1 : 0);
                    NudgeTo(run, WalkActor.Dog, (dogLane + 1) % WalkRun.LaneCount);
                }
                else
                {
                    Dodge(run);
                }

                count = run.CopyHazards(buffer);
                dogIndex = Find(buffer, count, WalkActor.Dog);
                if (dogIndex >= 0
                    && buffer[dogIndex].Lane == run.DjLane
                    && buffer[dogIndex].Distance <= 0.07f)
                {
                    overlapped = true;
                }

                run.Tick(0.02f);
                if (run.Crashed)
                    return false;
                if (overlapped)
                    return true;
            }

            return false;
        }

        private static void ApproachDjHazard(WalkRun run, out int lane, out float distance)
        {
            WalkHazard[] buffer = new WalkHazard[8];
            lane = -1;
            distance = 1f;
            for (int i = 0; i < 800 && run.Running; i++)
            {
                Dodge(run);
                int count = run.CopyHazards(buffer);
                int index = Find(buffer, count, WalkActor.Dj);
                if (index >= 0)
                {
                    lane = buffer[index].Lane;
                    distance = buffer[index].Distance;
                    float step = run.ScrollSpeed * 0.05f;
                    if (distance - step <= 0.09f)
                        break;
                }

                run.Tick(0.05f);
                Assert.IsFalse(run.Crashed);
            }

            Assert.GreaterOrEqual(lane, 0);
            Assert.Greater(distance, 0.07f);
            Assert.AreNotEqual(lane, run.DjLane);
        }

        private static int FirstLane(int seed)
        {
            WalkRun run = new WalkRun(1, seed);
            WalkHazard[] buffer = new WalkHazard[4];
            run.Tick(1f);
            Assert.AreEqual(0, run.CopyHazards(buffer));
            run.Tick(0.2f);
            Assert.AreEqual(1, run.CopyHazards(buffer));
            Assert.AreEqual(WalkActor.Dj, buffer[0].Actor);
            Assert.AreEqual(1f, buffer[0].Distance, 1e-4f);
            Assert.GreaterOrEqual(buffer[0].Lane, 0);
            Assert.Less(buffer[0].Lane, WalkRun.LaneCount);
            return buffer[0].Lane;
        }

        private static void Dodge(WalkRun run)
        {
            WalkHazard[] buffer = new WalkHazard[8];
            int count = run.CopyHazards(buffer);
            NudgeTo(run, WalkActor.Dj, SafeLane(WalkActor.Dj, buffer, count, run.DjLane));
            NudgeTo(run, WalkActor.Dog, SafeLane(WalkActor.Dog, buffer, count, run.DogLane));
        }

        private static int SafeLane(WalkActor actor, WalkHazard[] hazards, int count, int current)
        {
            bool blocked0 = false;
            bool blocked1 = false;
            bool blocked2 = false;
            for (int i = 0; i < count; i++)
            {
                if (hazards[i].Actor != actor)
                    continue;
                if (hazards[i].Lane == 0)
                    blocked0 = true;
                else if (hazards[i].Lane == 1)
                    blocked1 = true;
                else
                    blocked2 = true;
            }

            if (current == 0 && !blocked0)
                return 0;
            if (current == 1 && !blocked1)
                return 1;
            if (current == 2 && !blocked2)
                return 2;
            if (!blocked0)
                return 0;
            if (!blocked1)
                return 1;
            return 2;
        }

        private static void NudgeTo(WalkRun run, WalkActor actor, int lane)
        {
            int current = actor == WalkActor.Dj ? run.DjLane : run.DogLane;
            if (actor == WalkActor.Dj)
                run.NudgeDj(lane - current);
            else
                run.NudgeDog(lane - current);
        }

        private static int Find(WalkHazard[] hazards, int count, WalkActor actor)
        {
            for (int i = 0; i < count; i++)
            {
                if (hazards[i].Actor == actor)
                    return i;
            }

            return -1;
        }
    }
}
