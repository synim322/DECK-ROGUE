using System;

namespace GenerateTestLoops.Tracks
{
    /// <summary>
    /// Bass Reactor. Test loop only, not a licensed release.
    /// Dark open-hat pulse in PERC, sub and acid in LOW, two quiet FM pings in MUSIC.
    /// 120 BPM, eight bars, A minor.
    /// </summary>
    internal static class BassReactor
    {
        public static void Render(double[] low, double[] perc, double[] music)
        {
            for (int bar = 0; bar < LoopKit.Bars; bar++)
            {
                LoopKit.Chord chord = LoopKit.Bar(bar);
                double lift = LoopKit.Lift(bar);
                int growl = chord.Root - 12;
                if (growl < 28)
                    growl = chord.Root;

                for (int step = 0; step < LoopKit.StepsPerBar; step += 4)
                    LoopKit.Kick(perc, LoopKit.At(bar, step, false), 40d, 0.86d);

                LoopKit.Sub(low, LoopKit.At(bar, 0, false), chord.Root, 0.42d, 0.86d);
                LoopKit.Sub(low, LoopKit.At(bar, 8, false), chord.Root, 0.42d, 0.78d);
                Voice(low, LoopKit.At(bar, 0, false), growl, 0.18d, 0.2d);
                Voice(low, LoopKit.At(bar, 8, false), growl, 0.16d, 0.14d);

                double acid = 0.46d * lift;
                LoopKit.Acid(low, LoopKit.At(bar, 4, false), chord.Root, 0.12d, acid, 0.85d);
                LoopKit.Acid(low, LoopKit.At(bar, 7, false), chord.Fifth, 0.12d, acid * 0.85d, 0.85d);
                LoopKit.Acid(low, LoopKit.At(bar, 12, false), chord.Third, 0.12d, acid * 0.8d, 0.85d);

                LoopKit.Hat(perc, LoopKit.At(bar, 2, false), 0.42d, true, 5200);
                LoopKit.Hat(perc, LoopKit.At(bar, 6, false), 0.42d, true, 5200);
                LoopKit.Hat(perc, LoopKit.At(bar, 10, false), 0.42d, true, 5200);
                LoopKit.Hat(perc, LoopKit.At(bar, 14, false), 0.42d, true, 5200);

                LoopKit.Clap(perc, LoopKit.At(bar, 4, false), 0.5d, 5300);
                LoopKit.Clap(perc, LoopKit.At(bar, 12, false), 0.5d, 5300);

                if (bar == 0 || bar == 4)
                    LoopKit.Fm(music, LoopKit.At(bar, 4, false), chord.Fifth + 12, 0.12d, 0.14d, 2d, 1.05d);
                else if (bar == 1 || bar == 5)
                    LoopKit.Fm(music, LoopKit.At(bar, 12, false), chord.Root + 12, 0.1d, 0.07d, 2d, 0.7d);
            }
        }

        private static void Voice(double[] buffer, int start, int midi, double duration, double velocity)
        {
            if (!LoopKit.Diatonic(midi) || !LoopKit.Fits(start, duration))
                return;

            double freq = LoopKit.Hz(midi);
            int count = (int)(duration * LoopKit.SampleRate);
            for (int n = 0; n < count; n++)
            {
                int i = start + n;
                double t = n / (double)LoopKit.SampleRate;
                double attack = t < 0.008d ? t / 0.008d : 1d;
                double sine = Math.Sin(2d * Math.PI * freq * t);
                double remain = duration - t;
                double release = remain >= 0.02d ? 1d : (remain <= 0d ? 0d : remain / 0.02d);
                buffer[i] += Math.Tanh(sine * 1.15d) * attack * release * velocity;
            }
        }
    }
}
