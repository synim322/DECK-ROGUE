using DeckRogue.Core.Audio;
using DeckRogue.Core.Music;

namespace DeckRogue.Core.Run
{
    /// <summary>
    /// CueReady when a non-playing deck stays Loaded+Queued for at least one MusicClock bar.
    /// <see cref="ForceReady"/> keeps a loaded, silent deck ready even when it is not queued.
    /// </summary>
    public sealed class CueReadyTracker
    {
        private double _armedSinceA = -1d;
        private double _armedSinceB = -1d;
        private bool _readyA;
        private bool _readyB;
        private bool _forceA;
        private bool _forceB;

        public void Reset()
        {
            _armedSinceA = -1d;
            _armedSinceB = -1d;
            _readyA = false;
            _readyB = false;
            _forceA = false;
            _forceB = false;
        }

        /// <summary>
        /// Latch this deck. The next Tick keeps it ready while it is loaded and not playing,
        /// even if it is not queued. Playing or unloading clears the latch.
        /// </summary>
        public void ForceReady(DeckId deck)
        {
            if (deck == DeckId.A)
                _forceA = true;
            else
                _forceB = true;
        }

        public void Tick(MusicClock clock, DeckId deck, bool loaded, bool queued, bool playing)
        {
            if (clock == null)
                return;

            if (playing || !loaded)
            {
                SetArmedSince(deck, -1d);
                SetReady(deck, false);
                SetForced(deck, false);
                return;
            }

            if (IsForced(deck))
            {
                SetReady(deck, true);
                return;
            }

            if (!queued)
            {
                SetArmedSince(deck, -1d);
                SetReady(deck, false);
                return;
            }

            double since = ArmedSince(deck);
            if (since < 0d)
            {
                since = clock.Elapsed;
                SetArmedSince(deck, since);
            }

            SetReady(deck, clock.Elapsed - since >= clock.BarDuration);
        }

        public bool IsCueReady(DeckId deck)
        {
            return deck == DeckId.A ? _readyA : _readyB;
        }

        private double ArmedSince(DeckId deck)
        {
            return deck == DeckId.A ? _armedSinceA : _armedSinceB;
        }

        private void SetArmedSince(DeckId deck, double value)
        {
            if (deck == DeckId.A)
                _armedSinceA = value;
            else
                _armedSinceB = value;
        }

        private void SetReady(DeckId deck, bool ready)
        {
            if (deck == DeckId.A)
                _readyA = ready;
            else
                _readyB = ready;
        }

        private bool IsForced(DeckId deck)
        {
            return deck == DeckId.A ? _forceA : _forceB;
        }

        private void SetForced(DeckId deck, bool forced)
        {
            if (deck == DeckId.A)
                _forceA = forced;
            else
                _forceB = forced;
        }
    }
}
