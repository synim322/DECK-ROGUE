using System;
using System.Collections.Generic;
using DeckRogue.Core.Audio;

namespace DeckRogue.Core.Scoring
{
    // One musical memory per floor, not one score table per controller button.
    // Pitch-neutral: a move is heard through the dominant record, mix texture and recent history.
    public sealed class FloorResponse
    {
        public enum Voice { Neutral, Pressing, Contrast, Familiar, Worn }
        public enum Perk { None, Release, Relay, Weight, Space, Pulse, Arrival, Lift }

        [Serializable]
        public struct RememberedMove
        {
            public string track;
            public int gesture, texture, age, hits;
        }

        // Serialized only at save boundaries; relative ages survive a new DSP epoch.
        [Serializable]
        public sealed class History
        {
            public int version;
            public bool pressingSpent;
            public int previousTexture;
            public RememberedMove[] moves;
            public History Copy() => new History
            {
                version = version, pressingSpent = pressingSpent, previousTexture = previousTexture,
                moves = moves == null ? null : (RememberedMove[])moves.Clone()
            };
        }

        private readonly struct Motif : IEquatable<Motif>
        {
            private readonly string _track;
            private readonly ScoreKind _kind;
            private readonly int _texture;
            public Motif(string id, ScoreKind kind, int texture) { _track = id; _kind = kind; _texture = texture; }
            public RememberedMove Save(int age, int hits) => new RememberedMove
                { track = _track, gesture = (int)_kind, texture = _texture, age = age, hits = hits };
            public bool Equals(Motif o) => _kind == o._kind && _texture == o._texture && _track == o._track;
            public override bool Equals(object obj) => obj is Motif other && Equals(other);
            public override int GetHashCode() => unchecked((_track.GetHashCode() * 31 + (int)_kind) * 31 + _texture);
        }

        private struct Memory { public int Phrase, Hits; }
        private readonly Dictionary<Motif, Memory> _heard = new Dictionary<Motif, Memory>();
        private int _perkPhrase = int.MinValue;
        private int _lastTexture = -1;
        private History _pending;
        private string _listeningId = "";
        private int _stableTexture, _candidateTexture;
        private double _candidateSince;
        // A single knob flick on the scoring frame does not magically sound like a
        // new arrangement. The new timbre must stay in the room for half a beat.
        public void Listen(MixSnapshot s, double beatDuration)
        {
            string id = OnAir(s, out bool b);
            int moment = Texture(s, b);
            if (id != _listeningId || s.AudioTime < _candidateSince)
            {
                _listeningId = id;
                _stableTexture = _candidateTexture = moment;
                _candidateSince = s.AudioTime;
            }
            else if (moment != _candidateTexture)
            {
                _candidateTexture = moment;
                _candidateSince = s.AudioTime;
            }
            else if (s.AudioTime - _candidateSince >= beatDuration * 0.5d)
                _stableTexture = moment;
        }
        public void Reset() { _heard.Clear(); _perkPhrase = int.MinValue; _lastTexture = -1; _pending = null; _listeningId = ""; }

        public History Capture(int phrase)
        {
            if (_pending != null) return _pending.Copy();
            var recent = new List<RememberedMove>();
            foreach (var pair in _heard)
            {
                int age = phrase - pair.Value.Phrase;
                if (age >= 0 && age <= 3) recent.Add(pair.Key.Save(age, pair.Value.Hits));
            }
            return new History { version = 1, pressingSpent = _perkPhrase == phrase,
                previousTexture = _lastTexture, moves = recent.ToArray() };
        }

        public void Restore(History state)
        {
            Reset();
            if (state != null && state.version == 1) _pending = state.Copy();
        }

        public void Align(int phrase)
        {
            if (_pending == null) return;
            _perkPhrase = _pending.pressingSpent ? phrase : int.MinValue;
            _lastTexture = _pending.previousTexture >= -1 && _pending.previousTexture <= 5 ? _pending.previousTexture : -1;
            var rows = _pending.moves;
            for (int i = 0; rows != null && i < rows.Length && i < 256; i++)
            {
                var m = rows[i];
                if (string.IsNullOrEmpty(m.track) || m.gesture < 0 || m.gesture > (int)ScoreKind.LineLift ||
                    m.texture < 0 || m.texture > (m.track == "#phrase" ? 111 : 13) || m.age < 0 || m.age > 3 || m.hits < 1 || m.hits > 3) continue;
                _heard[new Motif(m.track, (ScoreKind)m.gesture, m.texture)] = new Memory { Phrase = phrase - m.age, Hits = m.hits };
            }
            _pending = null;
        }

        public const double MinimumProgramGain = 0.075d;

        // LOW already includes the deck gain; PERC/MUSIC in a snapshot are raw trims.
        public static double AudibleWeight(bool playing, double gain, double low, double perc, double music) =>
            !playing ? 0d : Math.Min(gain, Math.Max(low, gain * Math.Max(perc, music)));

        public static MixSnapshot HeardInputs(MixSnapshot s)
        {
            // A transport can run with all stems muted. Its queued start, filter or
            // loop must not score merely because the OTHER deck is filling the room.
            bool a = s.DeckAPlaying && AudibleWeight(true, s.GainA, s.LowA, s.PercA, s.MusicA) >= MinimumProgramGain;
            bool b = s.DeckBPlaying && AudibleWeight(true, s.GainB, s.LowB, s.PercB, s.MusicB) >= MinimumProgramGain;
            if (a == s.DeckAPlaying && b == s.DeckBPlaying) return s;
            return new MixSnapshot(s.AudioTime, s.Paused, a, b, a ? s.GainA : 0d, b ? s.GainB : 0d,
                a ? s.LowA : 0d, b ? s.LowB : 0d, s.TrackA, s.TrackB, s.ClubMatch, s.FilterA, s.FilterB,
                s.PercA, s.PercB, s.MusicA, s.MusicB, s.LoopBarsA, s.LoopBarsB, a && s.QuantizedStartA,
                b && s.QuantizedStartB, s.ChannelA, s.ChannelB, a && s.LoopWrappedA, b && s.LoopWrappedB);
        }

        public static string OnAir(MixSnapshot s, out bool sideB)
        {
            double a = AudibleWeight(s.DeckAPlaying, s.GainA, s.LowA, s.PercA, s.MusicA);
            double b = AudibleWeight(s.DeckBPlaying, s.GainB, s.LowB, s.PercB, s.MusicB);
            sideB = b >= a;
            if (s.Paused || Math.Max(a, b) < MinimumProgramGain) return "";
            return (sideB ? s.TrackB : s.TrackA) ?? "";
        }

        // Each reward gets an active pressing; affinities are curated, not id hashes.
        // Every pair includes a technique available on the starter rig.
        public static Perk Pressing(string trackId)
        {
            switch (RewardBody.ForTrack(trackId))
            {
                case RewardBody.Kind.Giraffe: case RewardBody.Kind.Crucible:
                case RewardBody.Kind.Speedboat: case RewardBody.Kind.ParadeFloat: return Perk.Release;
                case RewardBody.Kind.EmptyCoat: case RewardBody.Kind.PivotMirror:
                case RewardBody.Kind.Dish: case RewardBody.Kind.PrintingPress: return Perk.Relay;
                case RewardBody.Kind.IceCourier: case RewardBody.Kind.SubCabinet:
                case RewardBody.Kind.Retort: case RewardBody.Kind.TeslaCoil: return Perk.Weight;
                case RewardBody.Kind.GlassSheet: case RewardBody.Kind.SmokeColumn:
                case RewardBody.Kind.PipeOrgan: case RewardBody.Kind.TapeEcho: return Perk.Space;
                case RewardBody.Kind.Metronome: case RewardBody.Kind.HiHat:
                case RewardBody.Kind.PaddleWheel: case RewardBody.Kind.Till: return Perk.Pulse;
                case RewardBody.Kind.WeldingMask: case RewardBody.Kind.KeyholeDoor:
                case RewardBody.Kind.UprightPiano: case RewardBody.Kind.Coronation: return Perk.Arrival;
                case RewardBody.Kind.LampRope: case RewardBody.Kind.Chair:
                case RewardBody.Kind.VentFan: case RewardBody.Kind.CableCar: return Perk.Lift;
                default: return Perk.None;
            }
        }

        public static string CardLine(string id)
        {
            switch (Pressing(id))
            {
                case Perk.Release: return Locale.Pick("+3: drop or hard cut", "+3: дроп или резкий переход");
                case Perk.Relay: return Locale.Pick("+3: clean pass or prepared pass", "+3: чистый или подготовленный переход");
                case Perk.Weight: return Locale.Pick("+3: bass handoff or drop", "+3: передача баса или дроп");
                case Perk.Space: return Locale.Pick("+3: filter or bass handoff", "+3: фильтр или передача баса");
                case Perk.Pulse: return Locale.Pick("+3: phrase start or loop", "+3: старт в фразу или петля");
                case Perk.Arrival: return Locale.Pick("+3: phrase start or cue request", "+3: старт в фразу или кью по запросу");
                case Perk.Lift: return Locale.Pick("+3: smooth pass or line lift", "+3: плавный переход или подъём линии");
                default: return "";
            }
        }

        private static bool Fits(Perk perk, ScoreEvent e)
        {
            ScoreKind k = e.Kind;
            switch (perk)
            {
                case Perk.Release: return k == ScoreKind.Drop || (k == ScoreKind.CleanTransition && e.HardCut);
                case Perk.Relay: return k == ScoreKind.CleanTransition || k == ScoreKind.CleanPrepTransition;
                case Perk.Weight: return k == ScoreKind.BassHandoff || k == ScoreKind.Drop;
                case Perk.Space: return k == ScoreKind.FilterPhrase || k == ScoreKind.BassHandoff;
                case Perk.Pulse: return k == ScoreKind.PhraseStart || k == ScoreKind.LoopSnap;
                case Perk.Arrival: return k == ScoreKind.PhraseStart || k == ScoreKind.CueReadyHonor;
                case Perk.Lift: return (k == ScoreKind.CleanTransition && !e.HardCut) || k == ScoreKind.LineLift;
                default: return false;
            }
        }

        private static int Texture(MixSnapshot s, bool b)
        {
            double gain = b ? s.GainB : s.GainA;
            if ((b ? s.FilterB : s.FilterA) > 0.62d) return 1; // closed / muffled
            if ((b ? s.LowB : s.LowA) < gain * 0.25d) return 2; // low cleared
            if ((b ? s.MusicB : s.MusicA) < 0.40d) return 3;  // percussion exposed
            if ((b ? s.PercB : s.PercA) < 0.40d) return 4;    // pad exposed
            if (s.GainA > 0.35d && s.GainB > 0.35d && s.DeckAPlaying && s.DeckBPlaying) return 5;
            return 0;
        }

        // Called only for a new event id, after kit gates. Do not spend the phrase's
        // pressing charge on a refused action, a paused sample or a silent platter.
        public ScoreEvent Hear(ScoreEvent e, MixSnapshot s, int phrase, int stop, out Voice voice, int barInPhrase = -1)
        {
            Align(phrase);
            voice = Voice.Neutral;
            if (e.HypeDelta <= 0d) return e;
            string id = OnAir(s, out bool b);
            if (id.Length == 0) return e;
            int texture = id == _listeningId ? _stableTexture : Texture(s, b);
            var key = new Motif(id, e.Kind, texture + (e.HardCut ? 8 : 0));
            int repeats = 0;
            if (_heard.TryGetValue(key, out Memory old) && phrase >= old.Phrase && phrase - old.Phrase <= 3)
                repeats = old.Hits;
            _heard[key] = new Memory { Phrase = phrase, Hits = Math.Min(3, repeats + 1) };
            if (stop >= 4 && barInPhrase >= 0)
            {
                // Rotating four records through the same arrangement is still the same set.
                // Keep a second memory of *where* the audible shape landed, independent of title.
                var pulse = new Motif("#phrase", e.Kind, (barInPhrase & 7) + 8 * (texture + (e.HardCut ? 8 : 0)));
                int rhythmHits = 0;
                if (_heard.TryGetValue(pulse, out Memory m) && phrase >= m.Phrase && phrase - m.Phrase <= 3)
                    rhythmHits = m.Hits;
                _heard[pulse] = new Memory { Phrase = phrase, Hits = Math.Min(3, rhythmHits + 1) };
                repeats = Math.Max(repeats, Math.Max(0, rhythmHits - 1));
            }
            bool changed = _lastTexture >= 0 && _lastTexture != texture;
            _lastTexture = texture;

            // Opening room teaches the hands. In later rooms A/B/A/B on identical
            // sounding copies wears out; change texture, articulation or the record, or give it air.
            if (stop > 0 && repeats >= 1)
            {
                bool worn = repeats >= 2;
                double ratio = worn ? 0d : (stop >= 4 ? 0.25d : 0.50d);
                voice = worn ? Voice.Worn : Voice.Familiar;
                return new ScoreEvent(e.Id, e.Kind, e.HypeDelta * ratio, e.ReputationBase * ratio,
                    e.IsQuality && !worn, e.ResetsCombo, e.HardCut);
            }

            if (_perkPhrase != phrase && Fits(Pressing(id), e))
            {
                _perkPhrase = phrase;
                voice = Voice.Pressing;
                return e.WithBonus(3d, 0d);
            }
            if (stop > 0 && changed && s.ClubMatch)
            {
                voice = Voice.Contrast;
                return e.WithBonus(2d, 0d);
            }
            return e;
        }
    }
}
