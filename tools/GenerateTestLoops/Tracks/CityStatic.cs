using System;

namespace GenerateTestLoops.Tracks
{
    /// <summary>
    /// City Static. Test loop only, not a licensed release.
    /// Tight kick, rim, and odd hats in PERC, syncopated bass in LOW,
    /// a short radio pluck in MUSIC. 120 BPM, eight bars, A minor.
    /// </summary>
    internal static class CityStatic
    {
        public static void Render(double[] low, double[] perc, double[] music)
        {
            for (int bar = 0; bar < LoopKit.Bars; bar++)
            {
                LoopKit.Chord chord = LoopKit.Bar(bar);
                double bassVel = 0.76d * LoopKit.Lift(bar);

                for (int beat = 0; beat < 4; beat++)
                    LoopKit.Kick(perc, LoopKit.At(bar, beat * 4, false), 62d, 0.64d);

                Bass(low, bar, 0, chord.Root, bassVel * 0.62d);
                Bass(low, bar, 3, chord.Root, bassVel * 0.48d);
                Bass(low, bar, 8, chord.Fifth, bassVel);
                Bass(low, bar, 11, chord.Third, bassVel * 0.5d);

                LoopKit.Rim(perc, LoopKit.At(bar, 4, false), 0.58d);
                LoopKit.Rim(perc, LoopKit.At(bar, 12, false), 0.58d);
                for (int step = 1; step < LoopKit.StepsPerBar; step += 2)
                    LoopKit.Hat(perc, LoopKit.At(bar, step, false), 0.34d, false, 6100);

                if (bar == 0 || bar == 4)
                {
                    LoopKit.NoiseWash(music, LoopKit.AtEighth(bar, 1), 0.22d, 0.05d, 77 + bar, 1400d);
                    Riff(music, bar, 1, chord.Fifth + 12, chord.Root + 24, 1d);
                    Riff(music, bar, 6, chord.Third + 12, chord.Fifth + 24, 0.45d);
                }
                else if (bar == 1 || bar == 5)
                {
                    Riff(music, bar, 2, chord.Root + 12, chord.Fifth + 24, 0.35d);
                }
            }
        }

        private static void Bass(double[] buffer, int bar, int step, int midi, double velocity)
        {
            if (!LoopKit.Diatonic(midi))
                return;

            LoopKit.Bass(buffer, LoopKit.At(bar, step, false), midi, 0.12d, velocity, 1);
        }

        private static void Riff(double[] music, int bar, int eighth, int pluckMidi, int squareMidi, double velocity)
        {
            int at = LoopKit.AtEighth(bar, eighth);
            if (LoopKit.Diatonic(pluckMidi))
                LoopKit.Pluck(music, at, pluckMidi, 0.11d, 0.18d * velocity, 0.5d);
            Voice(music, at, squareMidi, 0.09d, 0.07d * velocity);
        }

        private static void Voice(double[] buffer, int start, int midi, double duration, double velocity)
        {
            if (!LoopKit.Diatonic(midi) || !LoopKit.Fits(start, duration))
                return;

            double freq = LoopKit.Hz(midi);
            int count = (int)(duration * LoopKit.SampleRate);
            int hold = LoopKit.SampleRate / 180;
            if (hold < 1)
                hold = 1;

            double held = 0d;
            const double releaseSeconds = 0.012d;
            for (int n = 0; n < count; n++)
            {
                if (n % hold == 0)
                {
                    double cycle = freq * n / LoopKit.SampleRate;
                    cycle -= Math.Floor(cycle);
                    held = cycle < 0.5d ? 0.7d : -0.7d;
                }

                int i = start + n;
                double t = n / (double)LoopKit.SampleRate;
                double attack = t < 0.003d ? t / 0.003d : 1d;
                double remain = duration - t;
                double release = remain >= releaseSeconds ? 1d : (remain > 0d ? remain / releaseSeconds : 0d);
                buffer[i] += held * attack * release * velocity;
            }
        }
    }
}
