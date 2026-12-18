// A deterministic clock and command sink for source tests. No Unity engine or DSP is implemented here.
// A separate Chromium OfflineAudioContext renders the game's real PCM from the resulting command trace.
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public static class Object { public static void Destroy(object ignored) { } }
    public class Transform { public void SetParent(Transform parent, bool preserve) { } }
    public class GameObject
    {
        private readonly string _name;
        public readonly Transform transform = new Transform();
        public GameObject(string name) { _name = name; }
        public T AddComponent<T>() where T : new()
        {
            var result = new T();
            if (result is AudioSource s) { s.Name = _name; AudioSource.Created.Add(s); }
            return result;
        }
    }

    public static class AudioSettings { public static double dspTime; }
    public static class AudioListener { public static bool pause; }
    public static class Mathf
    {
        public static float Clamp01(float v) => Math.Clamp(v, 0f, 1f);
        public static float Pow(float a, float b) => (float)Math.Pow(a, b);
        public static float Abs(float x) => MathF.Abs(x);
        public static float MoveTowards(float from, float to, float cap) => MathF.Abs(to - from) <= cap ? to : from + MathF.Sign(to - from) * cap;
    }

    public class AudioLowPassFilter { public float cutoffFrequency; public float lowpassResonanceQ; }
    public class AudioClip
    {
        public string Id;
        public int frequency = 48000;
        public int samples = 768000;
        public float length => samples / (float)frequency;
    }

    public class AudioSource
    {
        public sealed class PlayEvent
        {
            public string Voice, Clip;
            public double Start, Stop, Offset;
        }

        public static readonly List<AudioSource> Created = new List<AudioSource>();
        public static readonly List<PlayEvent> Events = new List<PlayEvent>();
        public static double Limit;
        public string Name;
        public bool playOnAwake, loop;
        public float spatialBlend, dopplerLevel, volume;
        public int priority;
        public AudioClip clip;
        private PlayEvent _next;
        private int _offset;

        public int timeSamples
        {
            get
            {
                if (_next == null || clip == null || AudioSettings.dspTime < _next.Start) return _offset;
                return (int)Math.Round((_next.Offset + AudioSettings.dspTime - _next.Start) * clip.frequency) % clip.samples;
            }
            set { _offset = value; }
        }
        public float time { get => clip == null ? 0f : timeSamples / (float)clip.frequency; set => _offset = (int)Math.Round((clip?.frequency ?? 48000) * (double)value); }
        public void Play() => PlayScheduled(AudioSettings.dspTime);
        public void PlayScheduled(double time)
        {
            _next = new PlayEvent { Voice = Name, Clip = clip.Id, Start = time, Stop = Limit, Offset = _offset / (double)clip.frequency };
            Events.Add(_next);
        }
        public void SetScheduledEndTime(double time) { if (_next != null) _next.Stop = Math.Min(_next.Stop, time); }
        public void Stop()
        {
            if (_next != null) _next.Stop = Math.Min(_next.Stop, AudioSettings.dspTime);
            _next = null;
            _offset = 0;
        }
    }
}
