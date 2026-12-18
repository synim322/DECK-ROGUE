using DeckRogue.Core;
using DeckRogue.Core.Meta;

namespace DeckRogue.Core.Run
{
    /// <summary>
    /// Which booth control the first-night lesson is pointing at.
    /// </summary>
    public enum CoachSpotlight
    {
        None = 0,
        StartSet = 1,
        Crate = 2,
        DeckAStart = 3,
        Crossfader = 4,
        DeckBStart = 5,
        Bass = 6,
        Filter = 7,
        Hype = 8,
        Pause = 9,
        Stems = 10,
        Loop = 11,
        Cue = 12,
        HardCut = 13
    }

    /// <summary>
    /// Which booth lesson is running. Starter is the first club.
    /// Filter, Stems, Loop, Cue, and HardCut each teach the one new layer.
    /// Earlier knobs stay.
    /// </summary>
    public enum CoachLesson
    {
        Starter = 0,
        Filter = 1,
        Stems = 2,
        Loop = 3,
        Cue = 4,
        HardCut = 5
    }

    /// <summary>
    /// One card of the first-club lesson. The view only draws this.
    /// </summary>
    public readonly struct CoachCard
    {
        public CoachCard(
            CoachSpotlight spotlight,
            string title,
            string body,
            bool requiresAction,
            int number,
            int count)
        {
            Spotlight = spotlight;
            Title = title ?? "";
            Body = body ?? "";
            RequiresAction = requiresAction;
            Number = number;
            Count = count;
        }

        public CoachSpotlight Spotlight { get; }
        public string Title { get; }
        public string Body { get; }

        /// <summary>
        /// The highlighted control still needs to be used. False means NEXT dismisses the card
        /// (explanation only, or the player already did it).
        /// </summary>
        public bool RequiresAction { get; }

        public int Number { get; }
        public int Count { get; }
    }

    /// <summary>
    /// What the booth observed this frame. The coach does not read Unity or the mixer.
    /// </summary>
    public struct CoachSignals
    {
        public bool InBooth;
        public bool PreClub;
        public bool Performing;
        public bool StoryOpen;
        public bool Paused;
        public bool SpotlightVisible;
        public bool CratePicked;
        public bool DeckALive;

        /// <summary>
        /// The listen card is done. The client sets this once deck A has been
        /// audible for about two seconds while that card is up. The coach does not count time.
        /// </summary>
        public bool Listened;

        public bool DeckBLive;

        /// <summary>
        /// Deck B is playing and its gain is at least <see cref="DeckRogue.Core.Scoring.DeckActionDetector.AudibleGain"/>.
        /// A queued deck and a silent nudge do not set this.
        /// </summary>
        public bool DeckBHeard;
        public float Crossfader;
        public bool BassKilled;

        /// <summary>
        /// The filter knob moved. Satisfies only the filter spotlight.
        /// </summary>
        public bool FilterMoved;

        /// <summary>
        /// A stem fader moved. Satisfies only the stems spotlight.
        /// </summary>
        public bool StemsMoved;
        public bool LoopEngaged;
        public bool CueArmed;
        public bool HardCut;
        public bool Acknowledged;
    }

    /// <summary>
    /// Booth lesson that advances when the player does the highlighted action.
    /// A required step ignores Acknowledged until that action happens.
    /// Steps already satisfied when they appear stay up until the player dismisses them.
    /// </summary>
    public sealed class FirstNightCoach
    {
        public const int MissingSpotlightLimit = 12;

        private readonly Step[] _steps;
        private int _index;
        private bool _finished;
        private bool _shown;
        private bool _everShown;
        private bool _satisfiedOnEntry;
        private bool _pauseUsed;
        private int _missing;

        public FirstNightCoach()
            : this(CoachLesson.Starter)
        {
        }

        public FirstNightCoach(CoachLesson lesson)
        {
            _steps = BuildSteps(lesson);
        }

        /// <summary>
        /// Next unfinished layer on <paramref name="kit"/>, in order Filter, Stems, Loop, Cue, HardCut.
        /// Starter wins while <paramref name="starterPending"/> is set, even if other layers are waiting.
        /// A layer missing from the kit is not taught. A finished lesson is skipped.
        /// When nothing is left, returns false and sets <paramref name="lesson"/> to <see cref="CoachLesson.Starter"/>.
        /// </summary>
        public static bool TryNextLesson(
            DeckKit kit,
            bool starterPending,
            bool filterDone,
            bool stemsDone,
            bool loopDone,
            bool cueDone,
            bool hardCutDone,
            out CoachLesson lesson)
        {
            if (starterPending)
            {
                lesson = CoachLesson.Starter;
                return true;
            }

            if (kit.Filter && !filterDone)
            {
                lesson = CoachLesson.Filter;
                return true;
            }

            if (kit.Stems && !stemsDone)
            {
                lesson = CoachLesson.Stems;
                return true;
            }

            if (kit.Loop && !loopDone)
            {
                lesson = CoachLesson.Loop;
                return true;
            }

            if (kit.Cue && !cueDone)
            {
                lesson = CoachLesson.Cue;
                return true;
            }

            if (kit.HardCut && !hardCutDone)
            {
                lesson = CoachLesson.HardCut;
                return true;
            }

            lesson = CoachLesson.Starter;
            return false;
        }

        public bool IsFinished
        {
            get { return _finished; }
        }

        /// <summary>True once a card has been shown, so a result screen we never taught does not burn the lesson.</summary>
        public bool WasShown
        {
            get { return _everShown; }
        }

        public bool TryGetCard(out CoachCard card)
        {
            if (_finished || _index < 0 || _index >= _steps.Length)
            {
                card = default(CoachCard);
                return false;
            }

            Step step = _steps[_index];
            bool already = _shown && _satisfiedOnEntry;
            string body = already && step.Already.Length > 0 ? step.Already : step.Body;
            card = new CoachCard(
                step.Spotlight,
                step.Title,
                body,
                step.RequiresAction && !already,
                _index + 1,
                _steps.Length);
            return true;
        }

        /// <summary>
        /// No-op. A lesson ends on the highlighted action, an explanation ack,
        /// or a spotlight that stays missing for <see cref="MissingSpotlightLimit"/> frames.
        /// </summary>
        public void Skip()
        {
        }

        public void Observe(CoachSignals signals)
        {
            if (_finished)
                return;

            if (!signals.InBooth)
            {
                _finished = true;
                return;
            }

            if (_index < 0 || _index >= _steps.Length)
            {
                _finished = true;
                return;
            }

            if (signals.StoryOpen)
                return;

            if (signals.Paused)
            {
                if (_shown && _steps[_index].Spotlight == CoachSpotlight.Pause)
                    _pauseUsed = true;
                return;
            }

            if (!signals.SpotlightVisible)
            {
                _missing++;
                if (_missing >= MissingSpotlightLimit)
                    Advance();
                return;
            }

            _missing = 0;
            Step step = _steps[_index];
            if (!_shown)
            {
                _shown = true;
                _everShown = true;
                _satisfiedOnEntry = IsSatisfied(step, signals);
                return;
            }

            if (_satisfiedOnEntry)
            {
                if (signals.Acknowledged)
                    Advance();
                return;
            }

            if (step.RequiresAction)
            {
                if (IsSatisfied(step, signals))
                    Advance();
                return;
            }

            if (signals.Acknowledged)
                Advance();
        }

        private void Advance()
        {
            _index++;
            _shown = false;
            _satisfiedOnEntry = false;
            _pauseUsed = false;
            _missing = 0;
            if (_index >= _steps.Length)
                _finished = true;
        }

        private bool IsSatisfied(Step step, CoachSignals signals)
        {
            switch (step.Spotlight)
            {
                case CoachSpotlight.StartSet:
                    return signals.Performing;
                case CoachSpotlight.Crate:
                    return signals.CratePicked;
                case CoachSpotlight.DeckAStart:
                    return signals.Listened;
                case CoachSpotlight.Crossfader:
                    return signals.DeckBHeard;
                case CoachSpotlight.DeckBStart:
                    return signals.DeckBLive;
                case CoachSpotlight.Bass:
                    return signals.BassKilled;
                case CoachSpotlight.Filter:
                    return signals.FilterMoved;
                case CoachSpotlight.Stems:
                    return signals.StemsMoved;
                case CoachSpotlight.Loop:
                    return signals.LoopEngaged;
                case CoachSpotlight.Cue:
                    return signals.CueArmed;
                case CoachSpotlight.HardCut:
                    return signals.HardCut;
                case CoachSpotlight.Pause:
                    return _pauseUsed;
                default:
                    return false;
            }
        }

        private static Step[] BuildSteps(CoachLesson lesson)
        {
            if (lesson == CoachLesson.Filter)
                return BuildFilterSteps();
            if (lesson == CoachLesson.Stems)
                return BuildStemsSteps();
            if (lesson == CoachLesson.Loop)
                return BuildLoopSteps();
            if (lesson == CoachLesson.Cue)
                return BuildCueSteps();
            if (lesson == CoachLesson.HardCut)
                return BuildHardCutSteps();
            return BuildStarterSteps();
        }

        private static Step[] BuildStarterSteps()
        {
            return new[]
            {
                new Step(
                    CoachSpotlight.DeckAStart,
                    Locale.Pick("Listen", "Слушай"),
                    Locale.Pick(
                        "The first record is already playing. All of it.",
                        "Первая уже играет. Весь кусок."),
                    Locale.Pick(
                        "The first record is already playing. All of it.",
                        "Первая уже играет. Весь кусок."),
                    true),
                new Step(
                    CoachSpotlight.Crate,
                    Locale.Pick("Pick the second", "Возьми вторую"),
                    Locale.Pick(
                        "Tap the chip. It lands on B.",
                        "Нажми фишку. Она сядет на B."),
                    Locale.Pick(
                        "A second record is already on B.",
                        "Вторая уже на B."),
                    true),
                new Step(
                    CoachSpotlight.DeckBStart,
                    Locale.Pick("Start B", "Старт B"),
                    Locale.Pick("Press START.", "Нажми СТАРТ."),
                    Locale.Pick(
                        "Deck B is already queued or on the air.",
                        "Дека B уже в очереди или в эфире."),
                    true),
                new Step(
                    CoachSpotlight.Crossfader,
                    Locale.Pick("Bring it in", "Введи её"),
                    Locale.Pick(
                        "Slide the fader slowly. Listen for B entering the blend.",
                        "Веди фейдер плавно. Услышь, как B входит в микс."),
                    Locale.Pick(
                        "Deck B is already what you hear.",
                        "Вторая пластинка уже слышна."),
                    true),
                new Step(
                    CoachSpotlight.Bass,
                    Locale.Pick("One low end", "Один низ"),
                    Locale.Pick(
                        "Two lows fight. Press BASS on the one leaving.",
                        "Два низа спорят. Нажми БАС у той, что уходит."),
                    Locale.Pick(
                        "Bass is already muted on a deck.",
                        "Бас уже заглушен на одной деке."),
                    true)
            };
        }

        private static Step[] BuildFilterSteps()
        {
            return new[]
            {
                new Step(
                    CoachSpotlight.Filter,
                    Locale.Pick("Roll the filter", "Крути фильтр"),
                    Locale.Pick(
                        "With A audible, drag FILTER. Listen to the hats fall away.",
                        "На звучащей A потяни ФИЛЬТР. Услышь, как уходят тарелки."),
                    Locale.Pick(
                        "FILTER already moved.",
                        "ФИЛЬТР уже сдвинут."),
                    true)
            };
        }

        private static Step[] BuildStemsSteps()
        {
            return new[]
            {
                new Step(
                    CoachSpotlight.Stems,
                    Locale.Pick("Trim the stems", "Подрежь полосы"),
                    Locale.Pick(
                        "With A audible, lower PERC. Hear the bass and melody without the hats, then bring them back.",
                        "На звучащей A опусти УДАР. Услышь бас и мелодию без тарелок, затем верни их."),
                    Locale.Pick(
                        "A stem already moved.",
                        "Полоса уже сдвинута."),
                    true)
            };
        }

        private static Step[] BuildLoopSteps()
        {
            return new[]
            {
                new Step(
                    CoachSpotlight.Loop,
                    Locale.Pick("Lock a loop", "Замкни петлю"),
                    Locale.Pick(
                        "Cycle LOOP for a 1/2/4-bar repeat. At 8 bars the full phrase plays.",
                        "Переключай ПЕТЛЮ на повтор 1/2/4 тактов. На 8 тактах звучит вся фраза."),
                    Locale.Pick(
                        "LOOP is already set.",
                        "ПЕТЛЯ уже стоит."),
                    true)
            };
        }

        private static Step[] BuildCueSteps()
        {
            return new[]
            {
                new Step(
                    CoachSpotlight.Cue,
                    Locale.Pick("Mark the cue", "Отметь кью"),
                    Locale.Pick(
                        "CUE resets the quiet deck on the next bar. Mix it in for the prepared-pass bonus.",
                        "КЬЮ запустит тихую деку с начала на следующем такте. Введи её в микс для бонуса."),
                    Locale.Pick(
                        "CUE is already set.",
                        "КЬЮ уже стоит."),
                    true)
            };
        }

        private static Step[] BuildHardCutSteps()
        {
            return new[]
            {
                new Step(
                    CoachSpotlight.HardCut,
                    Locale.Pick("Cut across", "Режь сразу"),
                    Locale.Pick(
                        "Prepare the other deck, then CUT on the first beat of a phrase for +8.",
                        "Подготовь вторую деку. РЕЗ на первой доле фразы даёт +8."),
                    Locale.Pick(
                        "CUT already threw the crossfader.",
                        "РЕЗ уже перебросил фейдер."),
                    true)
            };
        }

        private readonly struct Step
        {
            public Step(CoachSpotlight spotlight, string title, string body, string already, bool requiresAction)
            {
                Spotlight = spotlight;
                Title = title ?? "";
                Body = body ?? "";
                Already = already ?? "";
                RequiresAction = requiresAction;
            }

            public CoachSpotlight Spotlight { get; }
            public string Title { get; }
            public string Body { get; }
            public string Already { get; }
            public bool RequiresAction { get; }
        }
    }
}
