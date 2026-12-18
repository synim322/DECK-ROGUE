using System;
using DeckRogue.Core.Meta;

namespace DeckRogue.Core.Audio
{
    /// <summary>
    /// Passive mixer character during an actual two-record overlap. A console never
    /// amplifies outside the normalized range, unmutes a stem or colors the sole record.
    /// Ownership/controls are decided elsewhere; Rough is an exact bypass even in a full kit.
    /// </summary>
    public enum ConsoleCircuit { Dry, Cut, Strips, Latch, Ear, Knife }

    public static class ConsoleVoice
    {
        public static ConsoleCircuit For(string deckId)
        {
            switch (deckId)
            {
                case DeckCatalog.FilterId: return ConsoleCircuit.Cut;
                case DeckCatalog.StemsId: return ConsoleCircuit.Strips;
                case DeckCatalog.LoopId: return ConsoleCircuit.Latch;
                case DeckCatalog.CueId: return ConsoleCircuit.Ear;
                case DeckCatalog.HardCutId: return ConsoleCircuit.Knife;
                default: return ConsoleCircuit.Dry;
            }
        }

        public static string Label(ConsoleCircuit circuit)
        {
            switch (circuit)
            {
                case ConsoleCircuit.Cut: return Locale.Pick("Blend: soft tops", "Сведение: мягкий верх");
                case ConsoleCircuit.Strips: return Locale.Pick("Blend: drums A / music B", "Сведение: ударные A / музыка B");
                case ConsoleCircuit.Latch: return Locale.Pick("Blend: loop pulse", "Сведение: пульс петли");
                case ConsoleCircuit.Ear: return Locale.Pick("Blend: extra headroom", "Сведение: тише в центре");
                case ConsoleCircuit.Knife: return Locale.Pick("Blend: tight throw", "Сведение: резкий фейдер");
                default: return Locale.Pick("Blend: dry", "Сведение: без обработки");
            }
        }

        /// <summary>
        /// Full-speed key travel (fader units / second). The heard overlap spans are
        /// shorter on Ear and Knife, so compensate in the hand, not the scoring window.
        /// Their physical drag/cut curves are still distinct. Shift is a fine adjustment.
        /// </summary>
        public static double KeyboardFaderRate(ConsoleCircuit circuit, bool fine)
        {
            if (circuit == ConsoleCircuit.Knife) return fine ? 0.07d : 0.14d;
            if (circuit == ConsoleCircuit.Ear) return fine ? 0.085d : 0.17d;
            return fine ? 0.11d : 0.235d;
        }

        // These helpers operate in normalized fader/gain space, shared by every backend.
        internal static double Overlap(double position, double heardA, double heardB)
        {
            // A closed channel must not process the other record. Fade in as it enters.
            double side = Math.Min(heardA, heardB);
            double live = Math.Max(0d, Math.Min(1d, (side - 0.075d) / 0.325d));
            return 4d * position * (1d - position) * live;
        }

        internal static double KnifeThrow(double position, double overlap)
        {
            double tight = Math.Max(0d, Math.Min(1d, 0.5d + (position - 0.5d) * 1.80d));
            return position + overlap * (tight - position);
        }
    }
}
