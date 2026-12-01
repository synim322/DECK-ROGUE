using System;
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
        public bool DeckBLive;
        public float Crossfader;
        public bool BassKilled;
        public bool MixMoved;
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
        private const float FaderMove = 0.12f;

        private readonly Step[] _steps;
        private int _index;
        private bool _finished;
        private bool _shown;
        private bool _everShown;
        private bool _satisfiedOnEntry;
        private bool _faderArmed;
        private float _faderOrigin;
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
                if (step.Spotlight == CoachSpotlight.Crossfader)
                {
                    _faderOrigin = signals.Crossfader;
                    _faderArmed = true;
                }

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
            _faderArmed = false;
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
                    return signals.DeckALive;
                case CoachSpotlight.Crossfader:
                    return _faderArmed && Math.Abs(signals.Crossfader - _faderOrigin) >= FaderMove;
                case CoachSpotlight.DeckBStart:
                    return signals.DeckBLive;
                case CoachSpotlight.Bass:
                    return signals.BassKilled;
                case CoachSpotlight.Filter:
                case CoachSpotlight.Stems:
                    return signals.MixMoved;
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
                    CoachSpotlight.StartSet,
                    Locale.Pick("Open the night", "Открой ночь"),
                    Locale.Pick(
                        "START SET starts the clock on this club. This first deck is play, stop, the crossfader, and bass. Raise HYPE to the target before the clock ends and the room clears.",
                        "СТАРТ СЕТА запускает часы этого клуба. На первой деке — пуск, стоп, кроссфейдер и бас. Подними ХАЙП до цели, пока часы не кончились, и зал взят."),
                    Locale.Pick(
                        "The set is already running. START SET is what opens the clock.",
                        "Сет уже идёт. СТАРТ СЕТА как раз и открывает часы."),
                    true),
                new Step(
                    CoachSpotlight.Crate,
                    Locale.Pick("Pick a record", "Выбери пластинку"),
                    Locale.Pick(
                        "Tap a chip in the record row. It queues onto Deck A and lands on the next phrase. The crossfader stays where you left it.",
                        "Нажми фишку в ряду пластинок. Она встаёт в очередь на деку A и садится на следующей фразе. Кроссфейдер остаётся, где ты его оставил."),
                    Locale.Pick(
                        "A record is already queued. Those chips are how you pick the next one.",
                        "Пластинка уже в очереди. Этими фишками выбираешь следующую."),
                    true),
                new Step(
                    CoachSpotlight.DeckAStart,
                    Locale.Pick("Put Deck A on the air", "Выведи деку A в эфир"),
                    Locale.Pick(
                        "START queues this deck for the next bar. It does not cut Deck B. STOP takes it off. Tap the deck window so the list above loads there. The disc still swaps the record on that deck.",
                        "СТАРТ ставит эту деку на следующий такт. Деку B он не режет. СТОП снимает её. Нажми окно деки — список сверху сядет сюда. Диск по-прежнему меняет пластинку."),
                    Locale.Pick(
                        "Deck A is already on the air or waiting for the bar. START is what queues a silent deck.",
                        "Дека A уже в эфире или ждёт такт. СТАРТ ставит молчащую деку в очередь."),
                    true),
                new Step(
                    CoachSpotlight.Crossfader,
                    Locale.Pick("Blend the two decks", "Смешай две деки"),
                    Locale.Pick(
                        "Drag the crossfader toward B to bring Deck B up, toward A to pull it back. It stays where you leave it. Loading a record never moves it.",
                        "Тяни кроссфейдер к B, чтобы поднять деку B, к A — чтобы вернуть её. Он остаётся, где ты его отпустил. Загрузка пластинки его не двигает."),
                    Locale.Pick(
                        "You already moved the crossfader. Nudge it again if you want, or skip ahead.",
                        "Ты уже двигал кроссфейдер. Сдвинь ещё раз или пропусти шаг."),
                    true),
                new Step(
                    CoachSpotlight.DeckBStart,
                    Locale.Pick("Bring Deck B in", "Введи деку B"),
                    Locale.Pick(
                        "START on B queues that record for the next bar. Deck A keeps playing until the fader moves over. One deck comes in, the other goes out.",
                        "СТАРТ на B ставит эту пластинку на следующий такт. Дека A играет, пока фейдер не уйдёт к B. Одна дека входит, другая уходит."),
                    Locale.Pick(
                        "Deck B is already in. START is how a silent deck joins on the next bar.",
                        "Дека B уже в миксе. СТАРТ вводит молчащую деку на следующем такте."),
                    true),
                new Step(
                    CoachSpotlight.Bass,
                    Locale.Pick("Mute one low end", "Заглуши один низ"),
                    Locale.Pick(
                        "BASS kills only the bass on that deck. Two lows at once muddy the floor. Mute the quieter deck. Tap it again to bring the low end back.",
                        "БАС глушит только низ этой деки. Два низа сразу мутят пол. Заглуши более тихую деку. Нажми ещё раз — низ вернётся."),
                    Locale.Pick(
                        "Bass is already muted on a deck. Each BASS button belongs to that deck only.",
                        "Бас уже заглушен на одной деке. Кнопка БАС принадлежит только своей деке."),
                    true),
                new Step(
                    CoachSpotlight.Hype,
                    Locale.Pick("Hype is the goal", "Хайп — это цель"),
                    Locale.Pick(
                        "The number on the right is HYPE. Raise it to the target before the clock ends and the room clears. Clean transitions and drops raise it. A record this room knows lifts the crowd while it is the loudest deck.",
                        "Число справа — ХАЙП. Подними его до цели, пока часы не кончились, и зал взят. Чистые переходы и дропы его поднимают. Пластинка, которую этот зал знает, поднимает толпу, пока она самая громкая."),
                    "",
                    false),
                new Step(
                    CoachSpotlight.Pause,
                    Locale.Pick("Pause whenever", "Пауза в любой момент"),
                    Locale.Pick(
                        "PAUSE or Esc opens the menu. You can save the night and come back later. You are set. Mix the floor.",
                        "ПАУЗА или Esc открывает меню. Ночь можно сохранить и вернуться позже. Ты готов. Своди пол."),
                    "",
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
                        "FILTER is a new layer. Drag it to roll off the top of that deck. Knobs already on the booth stay.",
                        "ФИЛЬТР — новый слой. Тяни его, чтобы срезать верх этой деки. Ручки, которые уже на пульте, остаются."),
                    Locale.Pick(
                        "FILTER already moved. Knobs already on the booth stay.",
                        "ФИЛЬТР уже сдвинут. Ручки, которые уже на пульте, остаются."),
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
                        "PERC, MUSIC, and LINE are a new layer. Earlier knobs stay.",
                        "УДАР, МУЗЫКА и ЛИНИЯ — новый слой. Прежние ручки остаются."),
                    Locale.Pick(
                        "A stem already moved. PERC, MUSIC, and LINE stay. Earlier knobs stay.",
                        "Полоса уже сдвинута. УДАР, МУЗЫКА и ЛИНИЯ остаются. Прежние ручки остаются."),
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
                        "LOOP locks 1, 2, 4, or 8 bars on that deck. It is a new layer. Earlier knobs stay.",
                        "ПЕТЛЯ замыкает 1, 2, 4 или 8 тактов на этой деке. Это новый слой. Прежние ручки остаются."),
                    Locale.Pick(
                        "LOOP is already set. It locks 1, 2, 4, or 8 bars on that deck.",
                        "ПЕТЛЯ уже стоит. Она замыкает 1, 2, 4 или 8 тактов на этой деке."),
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
                        "CUE marks the waiting deck ready now, before it is on the air. It is a new layer. Earlier knobs stay.",
                        "КЬЮ отмечает ждущую деку готовой сейчас, до выхода в эфир. Это новый слой. Прежние ручки остаются."),
                    Locale.Pick(
                        "CUE is already set. The waiting deck is ready before it is on the air.",
                        "КЬЮ уже стоит. Ждущая дека готова до выхода в эфир."),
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
                        "CUT throws the crossfader to the other side in one press. It is a new layer. Earlier knobs stay.",
                        "РЕЗ перебрасывает кроссфейдер на другую сторону одним нажатием. Это новый слой. Прежние ручки остаются."),
                    Locale.Pick(
                        "CUT already threw the crossfader. One press sends it to the other side.",
                        "РЕЗ уже перебросил кроссфейдер. Одно нажатие отправляет его на другую сторону."),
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
