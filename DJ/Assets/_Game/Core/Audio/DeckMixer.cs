using System;
using System.Collections.Generic;

namespace DeckRogue.Core.Audio
{
    /// <summary>
    /// Equal-power crossfader, per-deck line fader, Bass Kill, filter intent, and PERC/MUSIC trims.
    /// Deck gain is crossfade × line. Stem gain is deck gain × stem trim × LOW mute. Filter does not scale gain.
    /// </summary>
    public sealed class DeckMixer
    {
        private readonly HashSet<long> _usedCommandIds = new HashSet<long>();
        private readonly bool[] _bassKilled = new bool[2];
        private readonly double[] _filter = new double[2];
        private readonly double[] _percTrim = new double[2];
        private readonly double[] _musicTrim = new double[2];
        private readonly double[] _line = new double[2];
        private double _position;
        private int _cutDeck = -1;
        private double _cutStart;
        private double _cutBeat;

        // The Knife's CUT paddle chokes the incoming tops in two sixteenth-note
        // windows over ONE beat. Bass stays straight. Manual fader and original trims
        // are untouched; another press may switch decks but cannot extend the pulse.
        public void TriggerCut(DeckId incoming, double audioTime, double beatDuration)
        {
            if (double.IsNaN(audioTime) || double.IsInfinity(audioTime) || !(beatDuration > 0d)
                || double.IsNaN(beatDuration) || double.IsInfinity(beatDuration)) return;
            if (_cutDeck >= 0 && audioTime >= _cutStart && audioTime < _cutStart + _cutBeat) return;
            _cutDeck = Index(incoming);
            _cutStart = audioTime;
            _cutBeat = beatDuration;
        }

        public double ProgramTrim(DeckId deck, StemId stem, double audioTime)
        {
            if (stem == StemId.Low) return IsBassKilled(deck) ? 0d : 1d;
            double trim = stem == StemId.Perc ? PercTrim(deck) : MusicTrim(deck);
            if (Index(deck) != _cutDeck || audioTime < _cutStart || audioTime >= _cutStart + _cutBeat)
                return trim;
            double beat = (audioTime - _cutStart) / _cutBeat;
            if (beat >= 0.25d && beat < 0.50d) return trim * 0.12d;
            if (beat >= 0.75d) return trim * 0.35d;
            return trim;
        }

        public readonly struct DeckProgram
        {
            public readonly double Gain, Low, Perc, Music, Filter;
            public DeckProgram(double gain, double low, double perc, double music, double filter)
            { Gain = gain; Low = low; Perc = perc; Music = music; Filter = filter; }
            public double AudibleLow => Gain * Low;
            public double Weight => Gain * Math.Max(Low, Math.Max(Perc, Music));
        }

        public readonly struct ProgramMix
        {
            public readonly double Bass, Perc, Music, Balance, Level, CircuitAmount;
            public readonly DeckProgram A, B;

            public ProgramMix(DeckProgram a, DeckProgram b, double circuitAmount)
            {
                A = a; B = b; CircuitAmount = circuitAmount;
                // Approximate spectral levels for the live pose/meter; not sample analysis.
                Bass = Power(a.AudibleLow * (1d - 0.18d * a.Filter), b.AudibleLow * (1d - 0.18d * b.Filter));
                Perc = Power(a.Gain * a.Perc * (1d - 0.92d * a.Filter), b.Gain * b.Perc * (1d - 0.92d * b.Filter));
                Music = Power(a.Gain * a.Music * (1d - 0.75d * a.Filter), b.Gain * b.Music * (1d - 0.75d * b.Filter));
                double sum = a.Weight + b.Weight;
                Balance = sum <= 0.0001d ? 0d : (b.Weight - a.Weight) / sum;
                Level = Math.Max(Bass, Math.Max(Perc, Music));
            }

            public DeckProgram For(DeckId deck) => deck == DeckId.A ? A : B;
        }

        public ConsoleCircuit Circuit { get; set; }
        public void CancelArticulation() { _cutDeck = -1; }

        /// <summary>
        /// Common source for audio targets, visual program bands and heard score inputs.
        /// beatPhase is relative to the music grid; shortLoop flags mean the DSP swap actually landed.
        /// </summary>
        public ProgramMix DescribeProgram(bool playingA, bool playingB, double audioTime,
            bool shortLoopA = false, bool shortLoopB = false, double beatPhase = 0d)
        {
            double ga = playingA ? DeckGain(DeckId.A) : 0d;
            double gb = playingB ? DeckGain(DeckId.B) : 0d;
            double overlap = Circuit == ConsoleCircuit.Dry ? 0d : ConsoleVoice.Overlap(_position,
                ga * Math.Max(_bassKilled[0] ? 0d : 1d, Math.Max(_percTrim[0], _musicTrim[0])),
                gb * Math.Max(_bassKilled[1] ? 0d : 1d, Math.Max(_percTrim[1], _musicTrim[1])));
            double shape = overlap;
            if (Circuit == ConsoleCircuit.Knife && overlap > 0d)
            {
                double curve = ConsoleVoice.KnifeThrow(_position, overlap);
                EqualPowerCrossfade.Evaluate(curve, out ga, out gb);
                ga *= _line[0]; gb *= _line[1];
                shape = Math.Min(1d, Math.Abs(curve - _position) * 10d);
            }
            if (Circuit == ConsoleCircuit.Latch && !shortLoopA && !shortLoopB) shape = 0d;

            return new ProgramMix(ReadBus(DeckId.A, ga, overlap, shortLoopA, audioTime, beatPhase),
                ReadBus(DeckId.B, gb, overlap, shortLoopB, audioTime, beatPhase), shape);
        }

        private DeckProgram ReadBus(DeckId deck, double gain, double blend, bool shortLoop, double time, double beatPhase)
        {
            double closed = FilterAmount(deck);
            double low = ProgramTrim(deck, StemId.Low, time);
            double perc = ProgramTrim(deck, StemId.Perc, time);
            double music = ProgramTrim(deck, StemId.Music, time);
            bool b = deck == DeckId.B;
            switch (Circuit)
            {
                case ConsoleCircuit.Cut:
                    double contour = blend * (0.35d + 0.35d * (b ? 1d - _position : _position));
                    closed += (1d - closed) * contour; // fully closed stays closed
                    // A resonant LPF alone can boost material just below the cutoff.
                    // Give the top-heavy buses real passive attenuation during the blend.
                    perc *= 1d - blend * 0.30d;
                    music *= 1d - blend * 0.28d;
                    break;
                case ConsoleCircuit.Strips:
                    if (b) perc *= 1d - blend * 0.57d;
                    else music *= 1d - blend * 0.57d;
                    break;
                case ConsoleCircuit.Latch:
                    if (shortLoop && beatPhase >= 0.50d && beatPhase < 0.78d)
                    { perc *= 1d - blend * 0.61d; music *= 1d - blend * 0.75d; }
                    break;
                case ConsoleCircuit.Ear:
                    gain *= 1d - blend * 0.28d;
                    break;
            }
            return new DeckProgram(gain, low, perc, music, closed);
        }

        private static double Power(double a, double b) => Math.Min(1d, Math.Sqrt(a * a + b * b));

        public DeckMixer()
        {
            for (int deck = 0; deck < 2; deck++)
            {
                _filter[deck] = 0d;
                _percTrim[deck] = 1d;
                _musicTrim[deck] = 1d;
                _line[deck] = 1d;
            }
        }

        public double Crossfader
        {
            get { return _position; }
        }

        public bool IsBassKilled(DeckId deck)
        {
            return _bassKilled[Index(deck)];
        }

        /// <summary>Low-pass closedness 0..1 (0 open, 1 fully filtered).</summary>
        public double FilterAmount(DeckId deck)
        {
            return _filter[Index(deck)];
        }

        /// <summary>Alias for <see cref="FilterAmount"/>.</summary>
        public double Filter(DeckId deck)
        {
            return FilterAmount(deck);
        }

        public double PercTrim(DeckId deck)
        {
            return _percTrim[Index(deck)];
        }

        public double MusicTrim(DeckId deck)
        {
            return _musicTrim[Index(deck)];
        }

        /// <summary>Channel fader 0..1. A line of 1 leaves the equal-power crossfade unchanged.</summary>
        public double LineGain(DeckId deck)
        {
            return _line[Index(deck)];
        }

        /// <summary>Direct filter set (no command id). Prefer MixerCommand for replay safety.</summary>
        public bool SetFilter(DeckId deck, double closedness)
        {
            if (double.IsNaN(closedness) || double.IsInfinity(closedness))
                return false;
            _filter[Index(deck)] = Clamp01(closedness);
            return true;
        }

        /// <summary>Direct PERC/MUSIC trim. LOW is rejected — use Bass Kill.</summary>
        public bool SetStemGain(DeckId deck, StemId stem, double gain)
        {
            if (double.IsNaN(gain) || double.IsInfinity(gain))
                return false;
            int i = Index(deck);
            if (stem == StemId.Perc)
            {
                _percTrim[i] = Clamp01(gain);
                return true;
            }

            if (stem == StemId.Music)
            {
                _musicTrim[i] = Clamp01(gain);
                return true;
            }

            return false;
        }

        public bool TryApply(MixerCommand command)
        {
            if (command.CommandId <= 0 || _usedCommandIds.Contains(command.CommandId))
                return false;

            if (command.Kind == MixerCommandKind.Crossfader)
            {
                if (double.IsNaN(command.Position) || double.IsInfinity(command.Position))
                    return false;
                _position = Clamp01(command.Position);
            }
            else if (command.Kind == MixerCommandKind.BassKill)
            {
                _bassKilled[Index(command.Deck)] = command.BassKilled;
            }
            else if (command.Kind == MixerCommandKind.Filter)
            {
                if (double.IsNaN(command.Position) || double.IsInfinity(command.Position))
                    return false;
                _filter[Index(command.Deck)] = Clamp01(command.Position);
            }
            else if (command.Kind == MixerCommandKind.PercGain)
            {
                if (double.IsNaN(command.Position) || double.IsInfinity(command.Position))
                    return false;
                _percTrim[Index(command.Deck)] = Clamp01(command.Position);
            }
            else if (command.Kind == MixerCommandKind.MusicGain)
            {
                if (double.IsNaN(command.Position) || double.IsInfinity(command.Position))
                    return false;
                _musicTrim[Index(command.Deck)] = Clamp01(command.Position);
            }
            else if (command.Kind == MixerCommandKind.LineGain)
            {
                if (double.IsNaN(command.Position) || double.IsInfinity(command.Position))
                    return false;
                _line[Index(command.Deck)] = Clamp01(command.Position);
            }
            else
            {
                return false;
            }

            _usedCommandIds.Add(command.CommandId);
            return true;
        }

        public double DeckGain(DeckId deck)
        {
            int index = Index(deck);
            EqualPowerCrossfade.Evaluate(_position, out double gainA, out double gainB);
            double crossfade = deck == DeckId.A ? gainA : gainB;
            return crossfade * _line[index];
        }

        public double StemGain(DeckId deck, StemId stem)
        {
            double gain = DeckGain(deck);
            if (stem == StemId.Low && IsBassKilled(deck))
                return 0d;
            if (stem == StemId.Perc)
                return gain * _percTrim[Index(deck)];
            if (stem == StemId.Music)
                return gain * _musicTrim[Index(deck)];
            return gain;
        }

        private static double Clamp01(double value)
        {
            if (value <= 0d)
                return 0d;
            if (value >= 1d)
                return 1d;
            return value;
        }

        private static int Index(DeckId deck)
        {
            if (deck != DeckId.A && deck != DeckId.B)
                throw new ArgumentOutOfRangeException(nameof(deck));
            return (int)deck;
        }
    }
}
