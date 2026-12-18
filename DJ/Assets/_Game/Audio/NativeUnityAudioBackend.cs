using System;
using DeckRogue.Core.Audio;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace DeckRogue.Audio
{
    public enum DeckStartStatus
    {
        Started = 0,
        AlreadyRunning = 1,
        TimeInThePast = 2,
        MissingClip = 3
    }

    /// <summary>
    /// Two decks, three stems each. Starts with <see cref="AudioSource.PlayScheduled"/>
    /// on <see cref="AudioSettings.dspTime"/> so the stems share one sample clock.
    /// Perc/Music trims are stem gains. Web uses a BiquadFilterNode spliced into Unity's
    /// channel; native keeps <see cref="AudioLowPassFilter"/>.
    /// </summary>
    public sealed class NativeUnityAudioBackend : IDisposable
    {
        public const float GainRampSeconds = 0.02f;

        // Open = essentially flat; closed = deep low-pass. Exponential Hz map.
        public const float FilterCutoffOpenHz = 22000f;
        public const float FilterCutoffClosedHz = 180f;

        private readonly GameObject _root;
        private readonly AudioSource[,] _sources = new AudioSource[2, 3];
        private readonly AudioLowPassFilter[,] _filters = new AudioLowPassFilter[2, 3];
        private readonly AudioSource[,] _spares = new AudioSource[2, 3];
        private readonly AudioLowPassFilter[,] _spareFilters = new AudioLowPassFilter[2, 3];
        private readonly bool[] _running = new bool[2];
        private readonly bool[] _stopping = new bool[2];
        private readonly double[] _startDsp = new double[2];
        private readonly float[] _deckTarget = new float[2];
        private readonly float[,] _stemTarget = new float[2, 3];
        private readonly float[,] _applied = new float[2, 3];
        private readonly float[] _filterAmount = new float[2];
        private readonly float[] _filterCutoff = new float[2];
        private readonly float[] _filterQ = new float[2];
        private readonly float[] _stopFade = new float[2];
        private readonly double[] _sliceLength = new double[2];
        private readonly double[] _sliceStart = new double[2];
        private readonly double[] _nextWrap = new double[2];
        private double _lastDsp;

        private readonly double[] _swapAt = new double[2];
        private readonly double[] _scheduledLength = new double[2];
        private readonly double[] _scheduledStart = new double[2];

        /// <summary>
        /// Schedule slice repeats on the DSP clock. The spare sources start exactly
        /// when the current sources end, so frame rate never drives the audio seek.
        /// Returns true once when a scheduled loop lands.
        /// </summary>
        public bool TickLoop(DeckId deck, double length, double barDuration)
        {
            int index = (int)deck;
            double now = AudioSettings.dspTime;
            if (!_running[index] || _stopping[index] || now < _startDsp[index]
                || barDuration <= 0d || AudioListener.pause)
                return false;

            bool landed = CompleteLoopSwap(index, now);
            if (_swapAt[index] > 0d)
                return landed;

            bool changed = length != _sliceLength[index];
            if (!changed && length <= 0d)
                return landed;
            if (!changed && now < _nextWrap[index] - 0.25d)
                return landed;

            AudioClip clip = _sources[index, 0].clip;
            if (clip == null)
                return landed;

            double boundary = _nextWrap[index];
            if (changed || boundary < now + 0.05d)
                boundary = _startDsp[index] + Math.Ceiling((now + 0.15d - _startDsp[index]) / barDuration) * barDuration;

            double sliceStart = _sliceStart[index];
            if (changed && length > 0d)
                sliceStart = Math.Floor(_sources[index, 0].time / length) * length;
            if (length <= 0d)
                sliceStart = (_sources[index, 0].time + boundary - now) % clip.length;

            for (int stem = 0; stem < 3; stem++)
            {
                AudioSource current = _sources[index, stem];
                AudioSource next = _spares[index, stem];
                next.Stop();
                next.clip = current.clip;
                next.timeSamples = (int)((long)Math.Round(sliceStart * next.clip.frequency) % next.clip.samples);
                next.PlayScheduled(boundary);
                current.SetScheduledEndTime(boundary);
            }
            _swapAt[index] = boundary;
            _scheduledLength[index] = length;
            _scheduledStart[index] = sliceStart;
            return landed;
        }

        private bool CompleteLoopSwap(int deck, double now)
        {
            if (_swapAt[deck] <= 0d || now < _swapAt[deck])
                return false;

            for (int stem = 0; stem < 3; stem++)
            {
                AudioSource old = _sources[deck, stem];
                _sources[deck, stem] = _spares[deck, stem];
                _spares[deck, stem] = old;
                AudioLowPassFilter oldFilter = _filters[deck, stem];
                _filters[deck, stem] = _spareFilters[deck, stem];
                _spareFilters[deck, stem] = oldFilter;
            }
            _sliceLength[deck] = _scheduledLength[deck];
            _sliceStart[deck] = _scheduledStart[deck];
            _nextWrap[deck] = _swapAt[deck] + _sliceLength[deck];
            _swapAt[deck] = 0d;
            return _sliceLength[deck] > 0d;
        }

        public NativeUnityAudioBackend()
        {
            _root = new GameObject("NativeUnityAudio");
            _lastDsp = AudioSettings.dspTime;
            for (int deck = 0; deck < 2; deck++)
            {
                _deckTarget[deck] = deck == 0 ? 1f : 0f;
                _stopFade[deck] = 1f;
                _filterAmount[deck] = 0f;
                _filterCutoff[deck] = CutoffHz(0f);
                _filterQ[deck] = ResonanceQ(0f);
                for (int stem = 0; stem < 3; stem++)
                {
                    _stemTarget[deck, stem] = 1f;
                    CreateChannel(deck, stem, "", out _sources[deck, stem], out _filters[deck, stem]);
                    CreateChannel(deck, stem, "_Loop", out _spares[deck, stem], out _spareFilters[deck, stem]);
                }
            }
        }

        private void CreateChannel(int deck, int stem, string suffix, out AudioSource source, out AudioLowPassFilter filter)
        {
            var child = new GameObject(((DeckId)deck) + "_" + ((StemId)stem) + suffix);
            child.transform.SetParent(_root.transform, false);
#if UNITY_WEBGL && !UNITY_EDITOR
            DeckRogue_BeginChannel(deck, stem);
#endif
            source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.priority = 64;
            source.volume = 0f;
            filter = child.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = FilterCutoffOpenHz;
            filter.lowpassResonanceQ = ResonanceQ(0f);
#if UNITY_WEBGL && !UNITY_EDITOR
            DeckRogue_CaptureChannel();
#endif
        }

        public bool IsRunning(DeckId deck)
        {
            return _running[(int)deck];
        }

        public double StartDspTime(DeckId deck)
        {
            return _startDsp[(int)deck];
        }

        public int CompletedLoops(DeckId deck, double clipLength, double dspNow)
        {
            int index = (int)deck;
            if (!_running[index] || clipLength <= 0d || dspNow < _startDsp[index])
                return 0;
            return (int)Math.Floor((dspNow - _startDsp[index]) / clipLength);
        }

        public void AssignClip(DeckId deck, StemId stem, AudioClip clip)
        {
            AudioSource source = _sources[(int)deck, (int)stem];
            source.clip = clip;
            source.loop = true;
        }

        public void PlayClipsNow(DeckId deck, AudioClip low, AudioClip percussion, AudioClip music)
        {
            int index = (int)deck;
            FinishStop(index);
            var clips = new[] { low, percussion, music };
            for (int stem = 0; stem < 3; stem++)
            {
                AudioSource source = _sources[index, stem];
                source.Stop();
                source.clip = clips[stem];
                source.loop = true;
                source.time = 0f;
                source.Play();
            }

            _running[index] = true;
            _stopping[index] = false;
            _stopFade[index] = 1f;
            _startDsp[index] = AudioSettings.dspTime;
        }

        public void SetDeckTarget(DeckId deck, float gain)
        {
            _deckTarget[(int)deck] = Mathf.Clamp01(gain);
        }

        /// <summary>One program frame written to both the primary and shadow loop sources.</summary>
        public void SetProgram(DeckId deck, DeckMixer.DeckProgram signal)
        {
            SetDeckTarget(deck, (float)signal.Gain);
            SetStemTarget(deck, StemId.Low, (float)signal.Low);
            SetStemTarget(deck, StemId.Perc, (float)signal.Perc);
            SetStemTarget(deck, StemId.Music, (float)signal.Music);
            SetFilterAmount(deck, (float)signal.Filter);
        }

        public bool IsShortLoopActive(DeckId deck) => _sliceLength[(int)deck] > 0d;

        public void SetStemTarget(DeckId deck, StemId stem, float gain)
        {
            _stemTarget[(int)deck, (int)stem] = Mathf.Clamp01(gain);
        }

        /// <summary>
        /// 0 = open (no audible low-pass), 1 = fully filtered. One cutoff for every stem on that deck.
        /// </summary>
        public void SetFilterAmount(DeckId deck, float amount)
        {
            int index = (int)deck;
            float clamped = Mathf.Clamp01(amount);
            if (Mathf.Abs(_filterAmount[index] - clamped) < 0.0001f) return;
            _filterAmount[index] = clamped;
#if UNITY_WEBGL && !UNITY_EDITOR
            PushWebFilter(index);
#endif
        }

        public void SetLowPass(DeckId deck, float closedness)
        {
            SetFilterAmount(deck, closedness);
        }

        public DeckStartStatus TryStartDeck(DeckId deck, double dspTime)
        {
            int index = (int)deck;
            if (_running[index])
                return DeckStartStatus.AlreadyRunning;

            for (int stem = 0; stem < 3; stem++)
            {
                if (_sources[index, stem].clip == null)
                    return DeckStartStatus.MissingClip;
            }

            double now = AudioSettings.dspTime;
            if (dspTime < now + 0.01d)
                return DeckStartStatus.TimeInThePast;

            for (int stem = 0; stem < 3; stem++)
            {
                AudioSource source = _sources[index, stem];
                source.time = 0f;
                source.PlayScheduled(dspTime);
            }

            _running[index] = true;
            _stopping[index] = false;
            _stopFade[index] = 1f;
            _startDsp[index] = dspTime;
            return DeckStartStatus.Started;
        }

        public DeckStartStatus TryCueDeck(DeckId deck, double dspTime)
        {
            int index = (int)deck;
            if (dspTime < AudioSettings.dspTime + 0.01d)
                return DeckStartStatus.TimeInThePast;
            for (int stem = 0; stem < 3; stem++)
            {
                if (_sources[index, stem].clip == null)
                    return DeckStartStatus.MissingClip;
            }
            FinishStop(index);
            return TryStartDeck(deck, dspTime);
        }

        public void BeginStop(DeckId deck)
        {
            int index = (int)deck;
            if (!_running[index])
                return;
            _stopping[index] = true;
        }

        /// <summary>Silence the deck immediately and drop its clips. Used when a level ends.</summary>
        public void CutNow(DeckId deck)
        {
            int index = (int)deck;
            FinishStop(index);
            _filterAmount[index] = 0f;
            _filterCutoff[index] = FilterCutoffOpenHz;
            _filterQ[index] = ResonanceQ(0f);
            for (int stem = 0; stem < 3; stem++)
            {
                _stemTarget[index, stem] = 1f;
                AudioSource source = _sources[index, stem];
                source.clip = null;
                _spares[index, stem].clip = null;
                _spareFilters[index, stem].cutoffFrequency = FilterCutoffOpenHz;
                _spareFilters[index, stem].lowpassResonanceQ = ResonanceQ(0f);
                AudioLowPassFilter filter = _filters[index, stem];
                filter.cutoffFrequency = FilterCutoffOpenHz;
                filter.lowpassResonanceQ = ResonanceQ(0f);
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            PushWebFilter(index);
#endif
        }

        public void Tick() => AdvanceTo(AudioSettings.dspTime);

        private void AdvanceTo(double now)
        {
            float dt = (float)Math.Max(0d, now - _lastDsp);
            _lastDsp = now;
            float step = GainRampSeconds <= 0f ? 1f : Mathf.Clamp01(dt / GainRampSeconds);
#if !(UNITY_WEBGL && !UNITY_EDITOR)
            // Same 20 ms time constant as BiquadFilterNode.setTargetAtTime. Do not run this on web.
            float filterBlend = GainRampSeconds <= 0f
                ? 1f
                : (float)(1d - Math.Exp(-dt / GainRampSeconds));
#endif

            for (int deck = 0; deck < 2; deck++)
            {
                if (_stopping[deck])
                    _stopFade[deck] = Mathf.MoveTowards(_stopFade[deck], 0f, step);

                for (int stem = 0; stem < 3; stem++)
                {
                    float target = _deckTarget[deck] * _stemTarget[deck, stem] * _stopFade[deck];
                    _applied[deck, stem] = Mathf.MoveTowards(_applied[deck, stem], target, step);
                    _sources[deck, stem].volume = _applied[deck, stem];
                    _spares[deck, stem].volume = _applied[deck, stem];
                }

#if !(UNITY_WEBGL && !UNITY_EDITOR)
                SmoothDeckFilter(deck, filterBlend);
#endif

                if (_stopping[deck] && _stopFade[deck] <= 0.001f)
                    FinishStop(deck);
            }
        }

        public void Dispose()
        {
            if (_root != null)
                UnityEngine.Object.Destroy(_root);
        }

        public static float CutoffHz(float amount01)
        {
            float t = Mathf.Clamp01(amount01);
            // Exponential: amount 0 → open, amount 1 → closed.
            return FilterCutoffClosedHz * Mathf.Pow(FilterCutoffOpenHz / FilterCutoffClosedHz, 1f - t);
        }

        /// <summary>
        /// DJ low-pass resonance. 1 at the ends, 2.4 at mid-sweep. Unity clamps Q below 1.
        /// </summary>
        public static float ResonanceQ(float amount01)
        {
            float t = Mathf.Clamp01(amount01);
            float bell = 4f * t * (1f - t);
            return 1f + bell * 1.4f;
        }

#if !(UNITY_WEBGL && !UNITY_EDITOR)
        private void SmoothDeckFilter(int deck, float blend)
        {
            float targetHz = CutoffHz(_filterAmount[deck]);
            float targetQ = ResonanceQ(_filterAmount[deck]);
            if (_filterCutoff[deck] == targetHz && _filterQ[deck] == targetQ)
                return;

            _filterCutoff[deck] += (targetHz - _filterCutoff[deck]) * blend;
            _filterQ[deck] += (targetQ - _filterQ[deck]) * blend;
            if (Mathf.Abs(_filterCutoff[deck] - targetHz) < 0.5f)
                _filterCutoff[deck] = targetHz;
            if (Mathf.Abs(_filterQ[deck] - targetQ) < 0.0005f)
                _filterQ[deck] = targetQ;

            for (int stem = 0; stem < 3; stem++)
            {
                AudioLowPassFilter filter = _filters[deck, stem];
                filter.cutoffFrequency = _filterCutoff[deck];
                filter.lowpassResonanceQ = _filterQ[deck];
                _spareFilters[deck, stem].cutoffFrequency = _filterCutoff[deck];
                _spareFilters[deck, stem].lowpassResonanceQ = _filterQ[deck];
            }
        }
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        private void PushWebFilter(int index)
        {
            DeckRogue_SetDeckFilter(index, CutoffHz(_filterAmount[index]), ResonanceQ(_filterAmount[index]));
        }

        [DllImport("__Internal")]
        private static extern void DeckRogue_BeginChannel(int deck, int stem);

        [DllImport("__Internal")]
        private static extern void DeckRogue_CaptureChannel();

        [DllImport("__Internal")]
        private static extern void DeckRogue_SetDeckFilter(int deck, float cutoffHz, float q);
#endif

        private void FinishStop(int deck)
        {
            _sliceLength[deck] = 0d;
            _swapAt[deck] = 0d;
            for (int stem = 0; stem < 3; stem++)
            {
                AudioSource source = _sources[deck, stem];
                source.Stop();
                source.volume = 0f;
                _spares[deck, stem].Stop();
                _spares[deck, stem].volume = 0f;
                _applied[deck, stem] = 0f;
            }

            _running[deck] = false;
            _stopping[deck] = false;
            _stopFade[deck] = 1f;
        }
    }
}
