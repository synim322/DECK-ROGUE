using System;

namespace GenerateTestLoops.Tracks
{
    /// <summary>
    /// Afterhours. Test loop only, not a licensed release.
    /// Half-time kick and shaker in PERC, held warm bass in LOW, a short pad entrance in MUSIC.
    /// 120 BPM, eight bars, A minor.
    /// </summary>
    internal static class Afterhours
    {
        public static void Render(double[] low, double[] perc, double[] music)
        {
            for (int bar = 0; bar < LoopKit.Bars; bar++)
            {
                LoopKit.Chord chord = LoopKit.Bar(bar);
                double lift = LoopKit.Lift(bar);
                double bass = 0.66d * lift;

                LoopKit.Kick(perc, LoopKit.At(bar, 0, false), 44d, 0.52d);
                LoopKit.Kick(perc, LoopKit.At(bar, 8, false), 44d, 0.44d);

                for (int step = 0; step < LoopKit.StepsPerBar; step++)
                    LoopKit.Shaker(perc, LoopKit.At(bar, step, false), 0.3d, 3300 + step);

                LoopKit.Clap(perc, LoopKit.At(bar, 8, false), 0.22d, 3400 + bar);

                LoopKit.Sub(low, LoopKit.At(bar, 0, false), chord.Root, 0.32d, 0.5d * lift);
                LoopKit.Bass(low, LoopKit.At(bar, 0, false), chord.Root, 0.28d, bass, 2);
                LoopKit.Bass(low, LoopKit.At(bar, 8, false), chord.Fifth, 0.26d, bass * 0.84d, 2);

                if (bar == 0 || bar == 4)
                    Entrance(music, bar, chord);
                else if (bar == 1 || bar == 5)
                    LoopKit.Fm(music, LoopKit.AtEighth(bar, 4), chord.Fifth + 12, 0.16d, 0.1d, 1d, 0.4d);
            }
        }

        private static void Entrance(double[] music, int bar, LoopKit.Chord chord)
        {
            int downbeat = LoopKit.At(bar, 0, false);
            LoopKit.Pad(music, downbeat, chord.Root + 12, 0.62d, 0.16d, 2);
            LoopKit.Pad(music, downbeat, chord.Fifth + 12, 0.62d, 0.1d, 2);
            Voice(music, downbeat, chord.Root + 12, 0.5d, 0.07d);
        }

        private static void Voice(double[] buffer, int start, int midi, double duration, double velocity)
        {
            if (!LoopKit.Fits(start, duration))
                return;

            double freq = LoopKit.Hz(midi);
            double detuned = freq * Math.Pow(2d, 8d / 1200d);
            int count = (int)(duration * LoopKit.SampleRate);
            double phase = 0d;
            double phaseB = 0d;
            const double release = 0.18d;
            for (int n = 0; n < count; n++)
            {
                int i = start + n;
                if (i >= buffer.Length)
                    break;
                double t = n / (double)LoopKit.SampleRate;
                phase += 2d * Math.PI * freq / LoopKit.SampleRate;
                phaseB += 2d * Math.PI * detuned / LoopKit.SampleRate;
                double chorus = 0.5d * (Math.Sin(phase) + Math.Sin(phaseB));
                double lfo = 0.75d + 0.25d * Math.Sin(2d * Math.PI * 0.3d * t);
                double attack = t < 0.02d ? t / 0.02d : 1d;
                double remain = duration - t;
                double tail = 1d;
                if (remain < release)
                    tail = remain <= 0d ? 0d : remain / release;
                buffer[i] += chorus * lfo * attack * tail * velocity;
            }
        }
    }
}
