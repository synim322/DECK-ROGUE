using System;
using DeckRogue.Core.Music;

namespace DeckRogue.Core.Scoring
{
    /// <summary>
    /// Empty start, the room gathering, then the blowout. DJ-126.
    /// </summary>
    public enum SetArcPhase
    {
        Start = 0,
        Gather = 1,
        Blowout = 2
    }

    /// <summary>
    /// DJ-126. While the set is performing, the room walks Start → Gather → Blowout.
    /// A drop-shaped rise or a clean dominant-deck change steps one phase forward.
    /// That one-gesture-one-phase reading is a playtest hypothesis, not a new mix level.
    /// Flat playback does neither, so it never reaches Blowout. Two beats of bass clash
    /// step the phase back one. Silence longer than two beats does not advance and steps
    /// back once per episode. Pause does neither.
    /// Levels and holds are the constants already on <see cref="DropDetector"/>,
    /// <see cref="BassConflictDetector"/>, <see cref="DeckActionDetector"/>, and the
    /// dominant-deck line on <see cref="TransitionEvaluator"/>. Filter is ignored.
    /// This arc does not pay Hype and does not end the set.
    /// </summary>
    public sealed class SetArc
    {
        private readonly MusicClock _clock;

        private bool _haveTime;
        private bool _resume;
        private double _lastTime;

        private double _cutSince = -1d;
        private bool _riseArmed;

        private double _hotSince = -1d;
        private bool _conflictLatched;

        private double _silentSince = -1d;
        private bool _silenceLatched;

        private bool _sidePrimed;
        private int _side = -1;
        private double _sideSince;
        private bool _tracking;
        private int _from = -1;
        private double _leftAt;
        private bool _pending;
        private int _to = -1;
        private double _arrivedAt;
        private int _arrivalPhrase;
        private int _arrivalBeatInBar;
        private int _arrivalBarInPhrase;
        private bool _bassDirty;
        private double _overlapSince = -1d;
        private int _closedPhrase = -1;

        public SetArc(MusicClock clock)
        {
            if (clock == null)
                throw new ArgumentNullException(nameof(clock));
            _clock = clock;
        }

        public SetArcPhase Phase { get; private set; }

        /// <summary>
        /// Motion passed into the step on the last sample that actually stepped: 1, -1, or 0.
        /// Pause, the first live sample, and the resume sample that only re-anchors report 0.
        /// </summary>
        public int LastMotion { get; private set; }

        public void Reset()
        {
            Phase = SetArcPhase.Start;
            LastMotion = 0;
            _haveTime = false;
            _resume = false;
            _lastTime = 0d;
            ClearMotion();
        }

        /// <summary>
        /// Reads one mix sample. The first live sample after a pause only re-anchors;
        /// the paused gap cannot finish a rise, a handoff, a clash, or a silence.
        /// </summary>
        public void Advance(MixSnapshot snapshot)
        {
            if (double.IsNaN(snapshot.AudioTime) || double.IsInfinity(snapshot.AudioTime))
                return;
            if (_haveTime && snapshot.AudioTime < _lastTime)
                return;

            if (snapshot.Paused)
            {
                LastMotion = 0;
                _resume = true;
                _haveTime = true;
                _lastTime = snapshot.AudioTime;
                return;
            }

            MusicPosition position = _clock.GetPosition(snapshot.AudioTime);
            bool stepping = _haveTime && !_resume;
            if (_resume)
                ClearMotion();
            _resume = false;
            _haveTime = true;
            _lastTime = snapshot.AudioTime;

            int motion = Note(snapshot, position);
            if (stepping)
            {
                LastMotion = motion;
                Apply(motion);
            }
            else
                LastMotion = 0;
        }

        private int Note(MixSnapshot snapshot, MusicPosition position)
        {
            bool conflict = ReadConflict(snapshot);
            bool silence = ReadSilence(snapshot);
            bool rise = ReadRise(snapshot, position);
            bool handoff = ReadHandoff(snapshot, position);
            if (conflict || silence)
                return -1;
            if (rise || handoff)
                return 1;
            return 0;
        }

        private void Apply(int motion)
        {
            if (motion > 0)
            {
                if (Phase == SetArcPhase.Start)
                    Phase = SetArcPhase.Gather;
                else if (Phase == SetArcPhase.Gather)
                    Phase = SetArcPhase.Blowout;
                return;
            }

            if (motion < 0)
            {
                if (Phase == SetArcPhase.Blowout)
                    Phase = SetArcPhase.Gather;
                else
                    Phase = SetArcPhase.Start;
            }
        }

        /// <summary>
        /// DropDetector's shape, without its Hype cooldown. Sum of lows under
        /// <see cref="DropDetector.CutThreshold"/> for at least one bar, then above
        /// <see cref="DropDetector.ReturnThreshold"/> on a bar downbeat, while a deck
        /// is heard at <see cref="DeckActionDetector.AudibleGain"/>. A center kill
        /// never gets the sum under the cut, so it does not arm.
        /// </summary>
        private bool ReadRise(MixSnapshot snapshot, MusicPosition position)
        {
            bool heard = (snapshot.DeckAPlaying && snapshot.GainA >= DeckActionDetector.AudibleGain)
                || (snapshot.DeckBPlaying && snapshot.GainB >= DeckActionDetector.AudibleGain);
            if (!heard)
            {
                ResetRise();
                return false;
            }

            double low = snapshot.LowA + snapshot.LowB;
            if (low < DropDetector.CutThreshold)
            {
                if (_cutSince < 0d)
                    _cutSince = snapshot.AudioTime;
                if (!_riseArmed && snapshot.AudioTime - _cutSince >= _clock.BarDuration)
                    _riseArmed = true;
                return false;
            }

            if (!_riseArmed)
            {
                _cutSince = -1d;
                return false;
            }

            if (low <= DropDetector.ReturnThreshold)
                return false;

            bool onBar = position.BeatInBar == 0;
            bool prepared = snapshot.AudioTime - _cutSince >= _clock.BarDuration;
            ResetRise();
            return onBar && prepared;
        }

        /// <summary>
        /// Both decks playing and both lows above <see cref="BassConflictDetector.Threshold"/>
        /// for two beats. One frame does not step. Center with both basses up is this case.
        /// </summary>
        private bool ReadConflict(MixSnapshot snapshot)
        {
            bool hot = snapshot.DeckAPlaying
                && snapshot.DeckBPlaying
                && snapshot.LowA > BassConflictDetector.Threshold
                && snapshot.LowB > BassConflictDetector.Threshold;
            if (!hot)
            {
                _hotSince = -1d;
                _conflictLatched = false;
                return false;
            }

            if (_hotSince < 0d)
                _hotSince = snapshot.AudioTime;
            if (_conflictLatched)
                return false;
            if (snapshot.AudioTime - _hotSince < _clock.BeatDuration * 2d)
                return false;

            _conflictLatched = true;
            return true;
        }

        /// <summary>
        /// Both gains under <see cref="DeckActionDetector.AudibleGain"/> for more than two beats.
        /// Bass kill leaves the gain up, so it is not silence. Pause never reaches this method.
        /// </summary>
        private bool ReadSilence(MixSnapshot snapshot)
        {
            bool silent = snapshot.GainA < DeckActionDetector.AudibleGain
                && snapshot.GainB < DeckActionDetector.AudibleGain;
            if (!silent)
            {
                _silentSince = -1d;
                _silenceLatched = false;
                return false;
            }

            if (_silentSince < 0d)
                _silentSince = snapshot.AudioTime;
            if (_silenceLatched)
                return false;
            if (snapshot.AudioTime - _silentSince <= _clock.BeatDuration * 2d)
                return false;

            _silenceLatched = true;
            return true;
        }

        /// <summary>
        /// One deck playing at <see cref="TransitionEvaluator.DominantGain"/>, the other gain
        /// at or under <see cref="DeckActionDetector.AudibleGain"/>, held a beat on the way
        /// out and a beat on the way in. Phrase landing: the gap is at most one beat.
        /// Bar landing: the gap is at least one bar. Both lows above
        /// <see cref="BassConflictDetector.Threshold"/> for two beats during the move
        /// make it dirty. Club match is not read.
        /// </summary>
        private bool ReadHandoff(MixSnapshot snapshot, MusicPosition position)
        {
            int side = DominantSide(snapshot);
            if (!_sidePrimed)
            {
                _sidePrimed = true;
                _side = side;
                _sideSince = snapshot.AudioTime;
                return false;
            }

            TrackOverlap(snapshot);

            if (_pending && side == _to && snapshot.AudioTime - _arrivedAt >= _clock.BeatDuration)
                return Finish();

            if (_pending && side != _to)
                Cancel();

            if (side == _side)
                return false;

            bool held = snapshot.AudioTime - _sideSince >= _clock.BeatDuration;
            if (side < 0)
            {
                if (_side >= 0 && held)
                    Begin(_side, snapshot.AudioTime);
                _side = -1;
                _sideSince = snapshot.AudioTime;
                return false;
            }

            if (_side >= 0 && side != _side && held)
                Begin(_side, snapshot.AudioTime);

            if (_tracking && side != _from)
                Arrive(side, snapshot, position);
            else
                Cancel();

            _side = side;
            _sideSince = snapshot.AudioTime;
            return false;
        }

        private bool Finish()
        {
            _pending = false;
            _tracking = false;
            double duration = _arrivedAt - _leftAt;
            bool onBar = _arrivalBeatInBar == 0;
            bool onPhrase = onBar && _arrivalBarInPhrase == 0;
            bool hard = duration <= _clock.BeatDuration + 1e-9d && onPhrase;
            bool smooth = duration + 1e-9d >= _clock.BarDuration && onBar;
            bool clean = (hard || smooth) && !_bassDirty;
            if (!clean)
                return false;
            if (_closedPhrase == _arrivalPhrase)
                return false;

            _closedPhrase = _arrivalPhrase;
            return true;
        }

        private void TrackOverlap(MixSnapshot snapshot)
        {
            if (!_tracking)
                return;

            bool overlap = snapshot.LowA > BassConflictDetector.Threshold
                && snapshot.LowB > BassConflictDetector.Threshold;
            if (!overlap)
            {
                _overlapSince = -1d;
                return;
            }

            if (_overlapSince < 0d)
                _overlapSince = snapshot.AudioTime;
            if (snapshot.AudioTime - _overlapSince >= _clock.BeatDuration * 2d)
                _bassDirty = true;
        }

        private void Begin(int from, double audioTime)
        {
            _tracking = true;
            _from = from;
            _leftAt = audioTime;
            _pending = false;
            _bassDirty = false;
            _overlapSince = -1d;
        }

        private void Arrive(int side, MixSnapshot snapshot, MusicPosition position)
        {
            _pending = true;
            _to = side;
            _arrivedAt = snapshot.AudioTime;
            _arrivalPhrase = position.Phrase;
            _arrivalBeatInBar = position.BeatInBar;
            _arrivalBarInPhrase = position.BarInPhrase;
        }

        private void Cancel()
        {
            _tracking = false;
            _pending = false;
            _bassDirty = false;
            _overlapSince = -1d;
        }

        private static int DominantSide(MixSnapshot snapshot)
        {
            if (snapshot.DeckAPlaying
                && snapshot.GainA >= TransitionEvaluator.DominantGain
                && snapshot.GainB <= DeckActionDetector.AudibleGain)
                return 0;
            if (snapshot.DeckBPlaying
                && snapshot.GainB >= TransitionEvaluator.DominantGain
                && snapshot.GainA <= DeckActionDetector.AudibleGain)
                return 1;
            return -1;
        }

        private void ResetRise()
        {
            _cutSince = -1d;
            _riseArmed = false;
        }

        private void ClearMotion()
        {
            ResetRise();
            _hotSince = -1d;
            _conflictLatched = false;
            _silentSince = -1d;
            _silenceLatched = false;
            _sidePrimed = false;
            _side = -1;
            _sideSince = 0d;
            _tracking = false;
            _from = -1;
            _leftAt = 0d;
            _pending = false;
            _to = -1;
            _arrivedAt = 0d;
            _arrivalPhrase = 0;
            _arrivalBeatInBar = 0;
            _arrivalBarInPhrase = 0;
            _bassDirty = false;
            _overlapSince = -1d;
            _closedPhrase = -1;
        }
    }
}
