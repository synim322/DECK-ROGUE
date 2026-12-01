namespace DeckRogue.Core.Scoring
{
    /// <summary>
    /// How the six-person row dances to whichever track is louder.
    /// Six verbs, not a sprite per catalog id. Reward tracks use the same hash (DJ-133 is the unique body).
    /// Dance пляшет, Hang висит, Stand стоит, Spin крутит, Step шагает, Sway качает.
    /// </summary>
    public enum CrowdVerb
    {
        Dance = 0,
        Hang = 1,
        Stand = 2,
        Spin = 3,
        Step = 4,
        Sway = 5
    }

    /// <summary>
    /// Stable verb for a track id: sum of character codes, modulo 6.
    /// Null and empty are Dance. The same id always lands on the same verb.
    /// </summary>
    public static class CrowdVerbMap
    {
        public static CrowdVerb For(string trackId)
        {
            if (trackId == null || trackId.Length == 0)
                return CrowdVerb.Dance;

            int sum = 0;
            for (int i = 0; i < trackId.Length; i++)
                sum += trackId[i];

            int index = sum % 6;
            if (index < 0)
                index += 6;
            return (CrowdVerb)index;
        }
    }

    /// <summary>
    /// One sample of a body. HeadDy and ArmDy are pixels, negative means up.
    /// Lean -1 and 1 are opposite sides. Knee 0 is straight, 1 is bent.
    /// </summary>
    public struct CrowdVerbPose
    {
        public int HeadDy; // pixels, negative means up
        public int ArmDy;
        public int Lean;   // -1, 0, or 1
        public int Knee;   // 0 straight, 1 bent
    }

    /// <summary>
    /// Pose table for a 32-ish pixel body. Offsets stay about -6..6.
    /// Beat 0..3; anything outside clamps. Bass off holds the same silhouette at half the travel.
    /// Reduced flashing does not add a strobe term — the beat pose is the whole sample.
    /// </summary>
    public static class CrowdVerbPoses
    {
        // verb * 4 + beat. Even beats are the steps; odd beats pass through.
        private static readonly CrowdVerbPose[] Table =
        {
            // Dance — centered bounce, knees in on the hit. Beat 2 steps higher than beat 0.
            Pose(-4, -4, 0, 1),
            Pose(-1, -2, 0, 0),
            Pose(-6, -2, 0, 1),
            Pose(0, -1, 0, 0),

            // Hang — head and arms drop, weight on one side.
            Pose(4, 6, 1, 0),
            Pose(3, 4, 1, 0),
            Pose(6, 5, 1, 1),
            Pose(3, 4, 1, 0),

            // Stand — upright. A small nod, then still.
            Pose(-2, 0, 0, 0),
            Pose(0, 0, 0, 0),
            Pose(-1, 0, 0, 0),
            Pose(0, 0, 0, 0),

            // Spin — arms up, lean swaps sides, knees bent on the turn.
            Pose(-2, -5, -1, 1),
            Pose(0, -3, 0, 1),
            Pose(-2, -5, 1, 1),
            Pose(0, -3, 0, 0),

            // Step — head dips into the foot, lean swaps.
            Pose(3, -3, 1, 1),
            Pose(1, -1, 0, 0),
            Pose(4, -2, -1, 1),
            Pose(1, -1, 0, 0),

            // Sway — rock with the arms low and the legs straight.
            Pose(2, 3, -1, 0),
            Pose(0, 1, 0, 0),
            Pose(2, 3, 1, 0),
            Pose(0, 1, 0, 0)
        };

        public static CrowdVerbPose Sample(CrowdVerb verb, int beat, bool bassHeard, bool reducedFlashing)
        {
            int index = VerbIndex(verb) * 4 + ClampBeat(beat);
            CrowdVerbPose pose = Table[index];
            if (!bassHeard)
                pose = Hold(pose);

            // Accepted so the drawer can pass the setting. This table has no strobe term.
            _ = reducedFlashing;
            return pose;
        }

        private static int VerbIndex(CrowdVerb verb)
        {
            int index = (int)verb;
            if (index < 0 || index > (int)CrowdVerb.Sway)
                return 0;
            return index;
        }

        private static int ClampBeat(int beat)
        {
            if (beat < 0)
                return 0;
            if (beat > 3)
                return 3;
            return beat;
        }

        private static CrowdVerbPose Hold(CrowdVerbPose full)
        {
            CrowdVerbPose held = full;
            held.HeadDy = full.HeadDy / 2;
            held.ArmDy = full.ArmDy / 2;
            return held;
        }

        private static CrowdVerbPose Pose(int headDy, int armDy, int lean, int knee)
        {
            CrowdVerbPose pose;
            pose.HeadDy = headDy;
            pose.ArmDy = armDy;
            pose.Lean = lean;
            pose.Knee = knee;
            return pose;
        }
    }
}
