namespace DeckRogue.Core.Scoring
{
    /// <summary>
    /// Stateful floor the client holds. Starts on rung 0.
    /// <see cref="Apply"/> forwards motion to <see cref="CrowdArcDensity.Step"/>.
    /// </summary>
    public sealed class CrowdLadder
    {
        public int Rung { get; private set; }

        public int Heads => CrowdArcDensity.HeadsForRung(Rung);

        public void Reset()
        {
            Rung = 0;
        }

        public void Apply(int motion)
        {
            Rung = CrowdArcDensity.Step(Rung, motion);
        }
    }
}
