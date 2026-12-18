using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using DeckRogue.Audio;
using DeckRogue.Core.Audio;
using DeckRogue.Core.Music;
using DeckRogue.Core.Time;
using UnityEngine;

namespace DeckRogue.Qa
{
    internal static class Program
    {
        const int Fps = 60;
        const int Seconds = 10;
        const double Start = 1;
        private static readonly JsonSerializerOptions Json = new JsonSerializerOptions { IncludeFields = true };
        private static readonly StemId[] Stems = { StemId.Low, StemId.Perc, StemId.Music };

        private static int Main(string[] args)
        {
            if (args.Length != 1)
            {
                Console.Error.WriteLine("Usage: dotnet run --project tools/qa/DeckRogue.AudioProbe -- output.json");
                return 2;
            }
            var results = new Dictionary<string, object>();
            foreach (ConsoleCircuit circuit in Enum.GetValues<ConsoleCircuit>())
                results[circuit.ToString()] = Capture(circuit, false);
            results["Transport"] = Capture(ConsoleCircuit.Dry, true);
            results["KnifePlain"] = Capture(ConsoleCircuit.Knife, false, 1);
            results["KnifePad"] = Capture(ConsoleCircuit.Knife, false, 2);
            File.WriteAllText(args[0], JsonSerializer.Serialize(new { Fps, Seconds, Programs = results }, Json));
            return 0;
        }

        private static object Capture(ConsoleCircuit circuit, bool transport, int knifePass = 0)
        {
            AudioSettings.dspTime = 0;
            AudioListener.pause = false;
            AudioSource.Created.Clear(); AudioSource.Events.Clear(); AudioSource.Limit = Seconds;
            using var backend = new NativeUnityAudioBackend();
            var mixer = new DeckMixer { Circuit = circuit };
            var time = new ManualTimeProvider();
            var clock = new MusicClock(time, 120d, 0d, Start);
            var scheduler = new DeckScheduler(clock);
            foreach (DeckId deck in new[] { DeckId.A, DeckId.B })
            {
                foreach (StemId stem in Stems)
                    backend.AssignClip(deck, stem, new AudioClip { Id = $"{deck}_{stem}" });
                var entry = scheduler.TryScheduleStart(deck, 1 + (int)deck, MusicalBoundary.Bar, .1);
                Must(entry.Accepted && Math.Abs(entry.StartAudioTime - Start) < 1e-10, "quantized initial downbeat was wrong");
                Must(backend.TryStartDeck(deck, entry.StartAudioTime) == DeckStartStatus.Started, "native start was rejected");
            }
            Must(mixer.TryApply(MixerCommand.BassKill(999999L, DeckId.B, true)), "keep one bass in the blend");
            var frames = new List<float[]>();
            int loopLand = 0, loopOff = 0;
            double cueAt = 0;
            for (int n = 0; n < Fps * Seconds; n++)
            {
                double t = n / (double)Fps;
                AudioSettings.dspTime = t;
                if (n == 3 * Fps + 15) Must(scheduler.TrySetLoopLengthBars(42, DeckId.A, 1), "enable loop failed");
                if (n == 7 * Fps + 10) Must(scheduler.TrySetLoopLengthBars(43, DeckId.A, 8), "disable loop failed");
                int bars = scheduler.GetLoopLengthBars(DeckId.A);
                bool previous = backend.IsShortLoopActive(DeckId.A);
                backend.TickLoop(DeckId.A, bars < 8 ? bars * clock.BarDuration : 0d, clock.BarDuration);
                bool active = backend.IsShortLoopActive(DeckId.A);
                if (active && !previous) loopLand++;
                if (!active && previous) loopOff++;
                // The B line is deliberately closed during the cue check. This uses the real
                // next-bar grid + native sample offset, not a JS restart approximating C#.
                if (transport && n == 4 * Fps + 1)
                {
                    cueAt = clock.GetNextBoundary(MusicalBoundary.Bar, t);
                    Must(backend.TryCueDeck(DeckId.B, cueAt) == DeckStartStatus.Started, "quiet CUE failed");
                    scheduler.NotePlayingFrom(DeckId.B, cueAt);
                }
                double position = t < 2d ? 0d : t < 3.5d ? ((t - 2d) * .39d / 1.5d) : t < 7.5d ? .39d : Math.Min(1d, .39d + .40d * (t - 7.5d));
                if (transport && t < 5d) position = 0;
                if (knifePass != 0 && t >= 5d)
                {
                    position = 1d;
                    if (n == 5 * Fps)
                    {
                        mixer.TryApply(MixerCommand.BassKill(999998L, DeckId.B, false));
                        if (knifePass == 2) mixer.TriggerCut(DeckId.B, t, clock.BeatDuration);
                    }
                }
                Must(mixer.TryApply(MixerCommand.Crossfader(100L + n, position)), "crossfader command not applied");
                bool Playing(DeckId deck) => scheduler.TryGetStart(deck, out double from) && t >= from;
                double beats = (t - clock.Origin) / clock.BeatDuration;
                double phase = beats - Math.Floor(beats);
                var mix = mixer.DescribeProgram(Playing(DeckId.A), Playing(DeckId.B), t, active, false, phase);
                backend.SetProgram(DeckId.A, mix.A); backend.SetProgram(DeckId.B, mix.B); backend.Tick();
                float Width(DeckId d, StemId stem) => AudioSource.Created.Single(s => s.Name == $"{d}_{stem}").volume;
                frames.Add(new float[] { (float)t,
                    Width(DeckId.A, StemId.Low), Width(DeckId.A, StemId.Perc), Width(DeckId.A, StemId.Music),
                    NativeUnityAudioBackend.CutoffHz((float)mix.A.Filter), NativeUnityAudioBackend.ResonanceQ((float)mix.A.Filter),
                    Width(DeckId.B, StemId.Low), Width(DeckId.B, StemId.Perc), Width(DeckId.B, StemId.Music),
                    NativeUnityAudioBackend.CutoffHz((float)mix.B.Filter), NativeUnityAudioBackend.ResonanceQ((float)mix.B.Filter) });
            }
            Must(loopLand == 1 && loopOff == 1, "short loop must land and release exactly once");
            var activeEvents = AudioSource.Events.Where(e => e.Stop > e.Start && e.Start < Seconds).ToArray();
            foreach (var group in activeEvents.GroupBy(e => new { Deck = e.Voice[0], e.Start, e.Stop, e.Offset }))
                Must(group.Count() == 3, "the three stems drifted or scheduled apart");
            Must(activeEvents.Any(e => e.Voice.StartsWith("A_") && e.Start == 5 && e.Offset == 2), "1-bar loop did not audibly seek to the intended bar");
            Must(activeEvents.Any(e => e.Voice.StartsWith("A_") && e.Start == 7 && e.Offset == 2), "1-bar loop did not repeat the same wave segment");
            Must(activeEvents.Any(e => e.Voice.StartsWith("A_") && e.Start == 9 && e.Offset == 4), "leaving the loop did not resume the next segment");
            if (transport)
                Must(cueAt == 5 && activeEvents.Any(e => e.Voice.StartsWith("B_") && e.Start == cueAt && e.Offset == 0), "CUE did not seek to sample zero on a bar");
            return new { Frames = frames, Events = activeEvents, LoopLanded = loopLand, LoopExited = loopOff, CueAt = cueAt };
        }

        private static void Must(bool ok, string error)
        {
            if (!ok) throw new InvalidOperationException(error);
        }
    }
}
