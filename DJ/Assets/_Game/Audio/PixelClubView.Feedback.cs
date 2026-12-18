using DeckRogue.Client;
using UnityEngine;

namespace DeckRogue.Audio
{
    public sealed partial class PixelClubView
    {
        private bool _mixLive, _mixFault, _mixBass, _mixQueued, _mixLoop;
        private float _mixBalance, _mixFilter, _mixPerc, _mixMusic, _mixEnergy;
        private float _eventAge = 8f, _eventStrength;
        private int _eventCue, _lastFeedbackSerial, _feedbackKey;
        private BoothReaction _eventReaction;
        private double _feedbackTime = -1d;
        private float _feedbackPhase;
        private string _feedbackClub;

        /// <summary>Reads actual mixer state; only scored events produce a celebration.</summary>
        public void SetMixFeedback(BoothSnapshot s, bool hidden)
        {
            string club = s.ClubLookId ?? s.Venue;
            bool reset = _feedbackTime < 0d || s.ElapsedSeconds < _feedbackTime || club != _feedbackClub;
            float dt = reset ? 0f : Mathf.Clamp((float)(s.ElapsedSeconds - _feedbackTime), 0f, 0.25f);
            float beats = reset || dt <= 0f ? 0f : Mathf.Repeat(s.MotionPhase - _feedbackPhase, 4f);
            _feedbackTime = s.ElapsedSeconds;
            _feedbackPhase = s.MotionPhase;
            _feedbackClub = club;
            _mixLive = !hidden && (s.A.Playing || s.B.Playing);
            _mixFault = !hidden && (s.BassClash || s.Cue == HallCue.Fault);
            _mixBass = s.DominantBassHeard;
            _mixQueued = !hidden && (s.A.Queued || s.B.Queued || s.CueReadyA || s.CueReadyB);
            _mixBalance = Mathf.Clamp01(s.Crossfader);
            float a = s.A.Playing ? Mathf.Cos(_mixBalance * Mathf.PI * 0.5f) * s.LineA : 0f;
            float b = s.B.Playing ? Mathf.Sin(_mixBalance * Mathf.PI * 0.5f) * s.LineB : 0f;
            SetPressingLevels(s, a, b, hidden);
            float sum = Mathf.Max(0.001f, a + b);
            _mixFilter = (s.FilterA * a + s.FilterB * b) / sum;
            _mixPerc = (s.PercA * a + s.PercB * b) / sum;
            _mixMusic = (s.MusicA * a + s.MusicB * b) / sum;
            if (_hasProgramMix)
            {
                _mixLive = _mixLive && _pressLevel > 0;
                _mixFault = _mixFault && _mixLive;
                _mixBass = _pressBass > .07f;
                _mixBalance = .5f + _pressBalance * .5f;
                _mixPerc = _pressPerc;
                _mixMusic = _pressMusic;
            }
            _mixLoop = (b > a ? s.LoopLengthBarsB : s.LoopLengthBars) > 0
                && (b > a ? s.LoopLengthBarsB : s.LoopLengthBars) < 8;
            float target = _mixLive && sum > 0.01f ? Mathf.Clamp01(s.Hype / 100f) : 0f;
            _mixEnergy = reset ? target : Mathf.MoveTowards(_mixEnergy, target, dt * 0.12f);
            if (reset || hidden)
            {
                _eventAge = 8f;
                _eventReaction = BoothReaction.None;
                _eventCue = HallCue.None;
                _lastFeedbackSerial = s.FeedbackSerial;
            }
            else if (s.FeedbackSerial != _lastFeedbackSerial)
            {
                _lastFeedbackSerial = s.FeedbackSerial;
                _eventAge = 0f;
                _eventReaction = s.Reaction;
                _eventCue = s.Cue;
            }
            else _eventAge += beats;
            bool success = _eventCue == HallCue.Clean || _eventCue == HallCue.Drop
                || _eventReaction != BoothReaction.None;
            _eventStrength = _mixLive && success && !_mixFault ? Mathf.Clamp01(1f - _eventAge / 4f) : 0f;

            // Keep the existing quarter-beat raster cadence, including on artwork-backed halls.
            int key = Mathf.RoundToInt(_mixEnergy * 16f)
                + Mathf.RoundToInt(_mixFilter * 12f) * 19
                + Mathf.RoundToInt(_mixBalance * 16f) * 251
                + Mathf.RoundToInt(_mixPerc * 8f) * 4253
                + Mathf.RoundToInt(_mixMusic * 8f) * 40009
                + Mathf.RoundToInt(_eventStrength * 16f) * 400003;
            key ^= (_mixLive ? 1 : 0) << 24;
            key ^= (_mixQueued ? 1 : 0) << 25;
            key ^= (_mixLoop ? 1 : 0) << 26;
            key ^= (GameSettings.ReducedFlashing ? 1 : 0) << 27;
            if (key != _feedbackKey) { _feedbackKey = key; _drawnBeat = -1; }
        }

        private void DrawMixLighting(float phase)
        {
            if (!_mixLive && !_mixFault) return;
            bool reduced = GameSettings.ReducedFlashing;
            float beat = reduced ? 0.3f : Mathf.Pow(1f - Mathf.Repeat(phase, 1f), 3f);
            Color32 tint = Color.Lerp(_pal.AccentA, _pal.AccentB, _mixBalance);
            float celebration = _mixFault ? 0f : _eventStrength;
            // Bass removal narrows the room; filters close the shafts. The controls remain untouched.
            float open = (1f - _mixFilter * 0.75f) * (_mixBass ? 1f : 0.45f);
            int spread = Mathf.RoundToInt(8f + open * (12f + _mixEnergy * 18f + celebration * 22f));
            float sweep = reduced ? 0f : Mathf.Sin((float)_feedbackTime * 0.35f) * (8f + 12f * _mixEnergy);
            if (_eventReaction == BoothReaction.Filter) sweep += Mathf.Sin(phase * Mathf.PI * 0.5f) * celebration * 18f;
            Color32 ray = tint;
            ray.a = (byte)(reduced ? 12 : Mathf.RoundToInt(8f + _mixEnergy * 10f + celebration * 12f));
            if (_mixFault) { ray = _pal.Amber; ray.a = 10; }
            for (int side = 0; side < 2; side++)
            {
                int source = side == 0 ? 116 : 352;
                for (int y = 42; y < 145; y += 2)
                {
                    float depth = (145f - y) / 103f;
                    int radius = Mathf.RoundToInt(2f + depth * spread);
                    int center = source + Mathf.RoundToInt(depth * sweep * (side == 0 ? 1f : -1f));
                    BlendRect(center - radius, y, radius * 2, 2, ray);
                }
            }

            // Musical layers have separate fixtures: percussion ticks, melody panels, bass cones.
            for (int i = 0; i < 12; i++)
            {
                Color32 panel = tint;
                panel.a = (byte)(15f + 30f * _mixMusic * (_mixFault ? 0.2f : 1f));
                BlendRect(24 + i * 38, 148, 18, 3, panel);
                Color32 tick = _pal.Mint;
                tick.a = (byte)((reduced ? 24f : 20f + beat * 42f) * _mixPerc);
                BlendRect(26 + i * 38, 36, 12, 2, tick);
            }
            Color32 cone = tint;
            cone.a = (byte)(_mixBass && !_mixFault ? (reduced ? 22 : 14 + beat * 36) : 5);
            BlendRect(12, 45, 24, 28, cone);
            BlendRect(444, 45, 24, 28, cone);

            if (_mixLoop || _eventReaction == BoothReaction.Loop && celebration > 0f)
            {
                Color32 loop = _pal.Amber; loop.a = 65;
                int step = reduced ? 0 : Mathf.FloorToInt(phase);
                for (int i = 0; i < 4; i++)
                    BlendRect(204 + i * 20, 42, 12, i == step ? 4 : 2, loop);
            }
            if (_mixQueued || _eventReaction == BoothReaction.Cue && celebration > 0f)
            {
                Color32 ready = _pal.Mint; ready.a = 65;
                BlendRect(196, 126, 4, 9, ready);
                BlendRect(280, 126, 4, 9, ready);
            }
            if (celebration > 0f)
            {
                Color32 accent = _eventCue == HallCue.Drop ? _pal.Mint : tint;
                accent.a = (byte)((reduced ? 24f : 65f) * celebration);
                int width = Mathf.RoundToInt(30f + (1f - celebration) * 205f);
                if (_eventReaction == BoothReaction.Cut) width = 228;
                BlendRect(240 - width, 31, width * 2, _eventCue == HallCue.Drop ? 4 : 2, accent);
                if (_eventReaction == BoothReaction.Stems)
                    for (int i = 0; i < 6; i++) BlendRect(60 + i * 64, 46, 4, 12, accent);
            }
            if (_mixFault)
            {
                Color32 warning = new Color32(231, 111, 128, 65);
                BlendRect(12, 30, 70, 2, warning);
                BlendRect(398, 30, 70, 2, warning);
            }
        }

        private void ReactBody(ref int x, ref int foot, int person, ref float phase)
        {
            if (!_mixLive || _theme == ClubTheme.TheStaticThrone) return;
            if (_mixFault) { phase = 0f; foot -= 2; return; }
            bool reduced = GameSettings.ReducedFlashing;
            if (!_mixBass || _mixFilter > 0.7f || _mixLoop)
                foot -= reduced ? 1 : 2;
            if (_eventStrength <= 0f) return;
            float wave = Mathf.Max(0f, _eventAge - (person % 5) * 0.12f);
            if (_eventCue == HallCue.Drop || _eventReaction == BoothReaction.Cut)
                foot += reduced ? 1 : Mathf.RoundToInt(Mathf.Sin(Mathf.Clamp01(wave / 1.5f) * Mathf.PI) * 8f * _eventStrength);
            else if (_eventReaction == BoothReaction.Filter)
                x += reduced ? 0 : Mathf.RoundToInt(Mathf.Sin(phase * Mathf.PI - person * 0.4f) * 4f * _eventStrength);
            else if (_eventReaction == BoothReaction.Loop)
                foot -= reduced ? 1 : Mathf.RoundToInt((1f + Mathf.Sin(phase * Mathf.PI)) * 2f);
            else if (_eventReaction == BoothReaction.Stems) phase = _feedbackPhase;
        }

        private void ReactDancer(ref int x, ref int foot, int person, ref DanceMove move, ref float phase)
        {
            if (_hasProgramMix && _pressLevel == 0) { move = DanceMove.Nod; phase = 0f; return; }
            if (!_mixLive || _theme == ClubTheme.TheStaticThrone) return;
            ReactBody(ref x, ref foot, person, ref phase);
            if (_mixFault) { move = DanceMove.Nod; phase = 0f; return; }
            ReactPressingDance(ref x, ref foot, person, ref move, ref phase);
            if (!_mixBass || _mixFilter > 0.7f || _mixLoop) move = DanceMove.Crouch;
            if (_eventStrength > 0f)
            {
                if (_eventCue == HallCue.Drop || _eventReaction == BoothReaction.Cut) move = DanceMove.Reach;
                else switch (_eventReaction)
                {
                    case BoothReaction.Filter: move = DanceMove.Sway; break;
                    case BoothReaction.Stems: move = DanceMove.Step; break;
                    case BoothReaction.Loop: move = DanceMove.Crouch; break;
                    case BoothReaction.Cue:
                        move = _eventAge >= (person % 6) * 0.2f ? DanceMove.Reach : DanceMove.Nod;
                        break;
                    default: move = (person % 3) == 0 ? DanceMove.Reach : DanceMove.Step; break;
                }
            }
            if (GameSettings.ReducedFlashing) phase = Mathf.Floor(phase * 2f) / 2f;
        }

        private void DrawAudienceGesture(int x, int foot, int person)
        {
            if (!_mixLive || _mixFault || _eventStrength <= 0f
                || _theme == ClubTheme.TheStaticThrone) return;
            // A few spectators film or clap; the whole floor never becomes one repeated sprite.
            if (person % 7 == 2 && _mixEnergy > 0.45f)
            {
                FillRect(x + 10, foot + 23, 2, 8, _pal.CrowdHot);
                FillRect(x + 8, foot + 30, 5, 7, _pal.Shadow);
                Color32 screen = _pal.AccentA; screen.a = 110;
                BlendRect(x + 9, foot + 32, 3, 4, screen);
            }
            else if (person % 5 == 1 && _eventCue == HallCue.Clean)
            {
                int gap = GameSettings.ReducedFlashing ? 2 : 1 + ((int)(_feedbackPhase * 2f) & 1) * 3;
                FillRect(x - gap - 2, foot + 30, 3, 3, _pal.CrowdHot);
                FillRect(x + gap, foot + 30, 3, 3, _pal.CrowdHot);
            }
        }
    }
}
