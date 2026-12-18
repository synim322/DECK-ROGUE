using System;
using DeckRogue.Core.Music;
using DeckRogue.Core.Scoring;

namespace DeckRogue.Core.Run
{
    // A room asks for a sound, not a particular button. Both routes through every invitation
    // are possible with a starter crossfader and two LOW switches. No RNG on the scoring frame.
    public sealed class FloorRequests
    {
        public enum Ask { None, Space, Weave, Hold }

        [Serializable]
        public sealed class State
        {
            public int version, ask, answers, rhythmMask;
            public State Copy() => new State { version = version, ask = ask, answers = answers, rhythmMask = rhythmMask };
        }

        public Ask Current { get; private set; }
        public int Needed { get; private set; }
        public int Answers { get; private set; }
        public bool Active => Answers < Needed;
        public int ProgressBars { get; private set; }

        private int _seedBit, _mask, _owner = -1, _gapBar;
        private string _held = "";
        private bool _shaded, _turned, _gapCounted;
        private double _since = -1d, _space, _weave, _hold, _ownerGap, _ownerHeld;

        public void Open(string club, int stop, bool boss, int seed)
        {
            Needed = boss || stop < 4 ? 0 : (stop < 8 ? 1 : 2);
            Answers = 0;
            _seedBit = (seed ^ stop) & 1;
            Current = !Active ? Ask.None :
                club == CampaignClubIds.DreamLounge || club == CampaignClubIds.GlassCathedral ? Ask.Space :
                club == CampaignClubIds.ChromePier || club == CampaignClubIds.NightExchange ? Ask.Weave : Ask.Hold;
            ResetPhrase();
        }

        private void ResetPhrase()
        {
            _mask = 0; _held = ""; _owner = -1; _space = _weave = _hold = _ownerGap = _ownerHeld = 0d;
            _shaded = _turned = _gapCounted = false; _since = -1d; ProgressBars = 0;
        }

        public State Capture() => new State { version = 1, ask = (int)Current, answers = Answers, rhythmMask = _mask };
        public void Restore(State s, bool oldSetWasUnderway)
        {
            if (s == null || s.version != 1)
            {
                // Older saves never promised a new request with one bar left.
                if (oldSetWasUnderway) { Answers = Needed; Current = Ask.None; }
                return;
            }
            Answers = Math.Min(Needed, Math.Max(0, s.answers));
            if (!Active) { Current = Ask.None; return; }
            if (s.ask >= 1 && s.ask <= 3) Current = (Ask)s.ask;
            _mask = s.rhythmMask & 255;
        }

        public void Suspend() { _since = -1d; }

        private static bool TwoPlaces(int mask) => (mask & (mask - 1)) != 0;
        private void Answer(bool alternate)
        {
            Answers++;
            if (!Active) Current = Ask.None;
            else Current = (Ask)(1 + (((int)Current - 1 + 1 + ((_seedBit + (alternate ? 1 : 0)) & 1)) % 3));
            ResetPhrase();
        }

        public void Hear(MixSnapshot s, MusicPosition pos, double bar)
        {
            if (!Active || s.Paused || !(bar > 0d)) return;
            double dt = _since >= 0d ? s.AudioTime - _since : 0d;
            // Do not count unobserved wall-clock time, e.g. a mobile app suspended in a quiet blend.
            if (dt < 0d || dt > bar * 0.5d)
            {
                _space = _weave = _hold = _ownerGap = _ownerHeld = 0d; _owner = -1; _gapCounted = _shaded = _turned = false;
                dt = 0d;
            }
            _since = s.AudioTime;
            double a = FloorResponse.AudibleWeight(s.DeckAPlaying, s.GainA, s.LowA, s.PercA, s.MusicA);
            double b = FloorResponse.AudibleWeight(s.DeckBPlaying, s.GainB, s.LowB, s.PercB, s.MusicB);
            bool playing = Math.Max(a, b) >= 0.35d;
            int owner = s.LowA >= 0.35d && s.LowB < 0.25d ? 0 :
                (s.LowB >= 0.35d && s.LowA < 0.25d ? 1 : -1);
            bool cleanBlend = a >= 0.35d && b >= 0.35d && owner >= 0;
            bool bassOut = playing && s.LowA + s.LowB < 0.25d;
            if (bassOut)
            {
                if (_space == 0d) _gapBar = pos.BarInPhrase;
                _space += dt;
                if (Current == Ask.Space && _space >= bar && !_gapCounted)
                { _mask |= 1 << _gapBar; _gapCounted = true; }
            }
            else { _space = 0d; _gapCounted = false; }
            _weave = cleanBlend ? _weave + dt : 0d;

            // Handoff is an actual switch of the SINGLE audible low within a sustained blend.
            bool both = a >= 0.35d && b >= 0.35d;
            if (!both || (s.LowA > 0.45d && s.LowB > 0.45d))
            { _owner = -1; _ownerHeld = _ownerGap = 0d; }
            else if (owner < 0)
            {
                // A player with two LOW buttons cannot switch them on precisely one frame.
                _ownerGap += dt;
                if (_ownerGap > bar * 0.5d) { _owner = -1; _ownerHeld = 0d; }
            }
            else
            {
                if (Current == Ask.Weave && _owner >= 0 && _owner != owner && _ownerHeld >= bar * 0.25d)
                    _mask |= 1 << pos.BarInPhrase;
                _ownerHeld = _owner == owner ? _ownerHeld + dt : 0d;
                _ownerGap = 0d;
                _owner = owner;
            }

            string lead = playing ? (b >= a ? s.TrackB : s.TrackA) : "";
            if (lead != _held || string.IsNullOrEmpty(lead))
            { _held = lead; _hold = 0; _shaded = _turned = false; }
            else _hold += dt;
            if (_space >= bar * 0.5d) _shaded = true;
            if (_shaded && playing && s.LowA + s.LowB >= 0.6d) _turned = true;

            switch (Current)
            {
                case Ask.Space:
                    ProgressBars = (int)(_space / bar);
                    if (_space >= 3d * bar || TwoPlaces(_mask)) Answer(_space < 3d * bar);
                    break;
                case Ask.Weave:
                    ProgressBars = (int)(_weave / bar);
                    if (_weave >= 2d * bar || TwoPlaces(_mask)) Answer(_weave < 2d * bar);
                    break;
                case Ask.Hold:
                    ProgressBars = (int)(_hold / bar);
                    if ((_hold >= 9d * bar && _turned) || _weave >= 3d * bar) Answer(_weave >= 3d * bar);
                    break;
            }
        }
    }
}
