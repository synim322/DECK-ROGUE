using DeckRogue.Core;

namespace DeckRogue.Core.Meta
{
    /// <summary>
    /// Which hub control the day lesson is pointing at.
    /// </summary>
    public enum HubSpotlight
    {
        None = 0,
        Pads = 1,
        Gear = 2,
        Decks = 3,
        Street = 4,
        Dog = 5,
        Booth = 6
    }

    /// <summary>
    /// One short card of the day-street lesson. The view only draws this.
    /// </summary>
    public readonly struct HubCard
    {
        public HubCard(
            HubSpotlight spotlight,
            string body,
            bool requiresAction,
            int number,
            int count)
        {
            Spotlight = spotlight;
            Body = body ?? "";
            RequiresAction = requiresAction;
            Number = number;
            Count = count;
        }

        public HubSpotlight Spotlight { get; }
        public string Body { get; }

        /// <summary>
        /// The highlighted control still needs to be used. False means NEXT dismisses the card.
        /// </summary>
        public bool RequiresAction { get; }

        public int Number { get; }
        public int Count { get; }
    }

    /// <summary>
    /// What the hub observed this frame. The coach does not read Unity.
    /// </summary>
    public struct HubSignals
    {
        public bool InShop;
        public bool InAlley;
        public bool SpotlightVisible;
        public bool Moved;
        public bool WalkAvailable;
        public bool BoothEntered;
        public bool Acknowledged;
    }

    /// <summary>
    /// First visit to the day street. Points at the control, then advances when it is used.
    /// A step already done when it appears stays up until NEXT.
    /// Leaving the hub does not finish the lesson; the basement shows it again.
    /// </summary>
    public sealed class HubCoach
    {
        public const int MissingSpotlightLimit = 12;

        private readonly Step[] _steps;
        private int _index;
        private bool _finished;
        private bool _shown;
        private bool _everShown;
        private bool _satisfiedOnEntry;
        private bool _dogSeen;
        private int _missing;

        public HubCoach()
        {
            _steps = BuildSteps();
        }

        public bool IsFinished
        {
            get { return _finished; }
        }

        /// <summary>True once a card has been shown, so a lesson we never drew does not burn the flag.</summary>
        public bool WasShown
        {
            get { return _everShown; }
        }

        public bool TryGetCard(out HubCard card)
        {
            if (_finished || _index < 0 || _index >= _steps.Length)
            {
                card = default(HubCard);
                return false;
            }

            Step step = _steps[_index];
            bool already = _shown && _satisfiedOnEntry;
            string body = already && step.Already.Length > 0 ? step.Already : step.Body;
            card = new HubCard(
                step.Spotlight,
                body,
                step.RequiresAction && !already,
                _index + 1,
                _steps.Length);
            return true;
        }

        public void Observe(HubSignals signals)
        {
            if (_finished)
                return;

            if (_index < 0 || _index >= _steps.Length)
            {
                _finished = true;
                return;
            }

            Step step = _steps[_index];
            if (signals.InAlley && step.Spotlight != HubSpotlight.Dog)
                return;

            if (signals.InAlley && step.Spotlight == HubSpotlight.Dog)
            {
                if (_shown)
                    _dogSeen = true;
                return;
            }

            if (!InRoom(step.Spotlight, signals))
            {
                if (IsSatisfied(step, signals))
                {
                    if (!_shown)
                    {
                        _shown = true;
                        _everShown = true;
                    }

                    if (!_satisfiedOnEntry)
                        Advance();
                }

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
            if (!_shown)
            {
                _shown = true;
                _everShown = true;
                if (step.Spotlight == HubSpotlight.Booth && signals.BoothEntered)
                {
                    Advance();
                    return;
                }

                _satisfiedOnEntry = IsSatisfied(step, signals);
                return;
            }

            if (_satisfiedOnEntry)
            {
                if (signals.Acknowledged)
                    Advance();
                return;
            }

            if (IsSatisfied(step, signals))
            {
                Advance();
                return;
            }

            if (!step.RequiresAction && signals.Acknowledged)
                Advance();
        }

        private void Advance()
        {
            _index++;
            _shown = false;
            _satisfiedOnEntry = false;
            _dogSeen = false;
            _missing = 0;
            if (_index >= _steps.Length)
                _finished = true;
        }

        private static bool InRoom(HubSpotlight spotlight, HubSignals signals)
        {
            if (spotlight == HubSpotlight.Decks || spotlight == HubSpotlight.Street)
                return signals.InShop;
            return !signals.InShop;
        }

        private bool IsSatisfied(Step step, HubSignals signals)
        {
            switch (step.Spotlight)
            {
                case HubSpotlight.Pads:
                    return signals.Moved || signals.InShop;
                case HubSpotlight.Gear:
                    return signals.InShop;
                case HubSpotlight.Decks:
                case HubSpotlight.Street:
                    return !signals.InShop;
                case HubSpotlight.Dog:
                    return _dogSeen || !signals.WalkAvailable;
                case HubSpotlight.Booth:
                    return signals.BoothEntered;
                default:
                    return false;
            }
        }

        private static Step[] BuildSteps()
        {
            return new[]
            {
                new Step(
                    HubSpotlight.Pads,
                    Locale.Pick(
                        "Hold an arrow. Let go and you stop.",
                        "Держи стрелку. Отпустил — стоишь."),
                    Locale.Pick(
                        "The arrows walk the street. Three ways.",
                        "Стрелки водят по улице. Три хода."),
                    true),
                new Step(
                    HubSpotlight.Gear,
                    Locale.Pick(
                        "Hold left. That door is the shop.",
                        "Держи лево. Там магазин."),
                    Locale.Pick(
                        "Left is the shop.",
                        "Лево — магазин."),
                    true),
                new Step(
                    HubSpotlight.Decks,
                    Locale.Pick(
                        "A card spends coins and puts that deck on the booth.",
                        "Карточка списывает монеты и ставит деку на пульт."),
                    "",
                    false),
                new Step(
                    HubSpotlight.Street,
                    Locale.Pick(
                        "Press this door to go back to the street.",
                        "Нажми эту дверь — на улицу."),
                    Locale.Pick(
                        "This door returns to the street.",
                        "Эта дверь возвращает на улицу."),
                    true),
                new Step(
                    HubSpotlight.Dog,
                    Locale.Pick(
                        "Hold right. The dog. One walk a day.",
                        "Держи право. Собака. Одна прогулка за день."),
                    Locale.Pick(
                        "Already walked. Right is once a day.",
                        "Уже гуляли. Направо — раз в день."),
                    true),
                new Step(
                    HubSpotlight.Booth,
                    Locale.Pick(
                        "Press the booth door, or walk up.",
                        "Нажми дверь пульта или иди вверх."),
                    Locale.Pick(
                        "The booth door opens the night.",
                        "Дверь пульта открывает ночь."),
                    true)
            };
        }

        private readonly struct Step
        {
            public Step(HubSpotlight spotlight, string body, string already, bool requiresAction)
            {
                Spotlight = spotlight;
                Body = body ?? "";
                Already = already ?? "";
                RequiresAction = requiresAction;
            }

            public HubSpotlight Spotlight { get; }
            public string Body { get; }
            public string Already { get; }
            public bool RequiresAction { get; }
        }
    }
}
