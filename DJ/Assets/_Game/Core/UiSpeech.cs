namespace DeckRogue.Core
{
    /// <summary>
    /// Shared words that show up on the booth: genres, moods, score names, scheduler faults.
    /// Record titles stay as printed names. These lines are the sentences around them.
    /// </summary>
    public static class UiSpeech
    {
        public static string Genre(string genre)
        {
            switch (genre)
            {
                case "House": return Locale.Pick(genre, "Хаус");
                case "Tech House": return Locale.Pick(genre, "Тех-хаус");
                case "Deep House": return Locale.Pick(genre, "Дип-хаус");
                case "Electro House": return Locale.Pick(genre, "Электро-хаус");
                case "Warehouse Techno": return Locale.Pick(genre, "Складской техно");
                case "Bass Tech": return Locale.Pick(genre, "Бас-тех");
                case "Acid House": return Locale.Pick(genre, "Эйсид-хаус");
                case "Industrial": return Locale.Pick(genre, "Индастриал");
                case "Electro": return Locale.Pick(genre, "Электро");
                case "Glass Techno": return Locale.Pick(genre, "Стеклянный техно");
                case "Dub Techno": return Locale.Pick(genre, "Даб-техно");
                case "Broken Techno": return Locale.Pick(genre, "Ломаный техно");
                default: return genre ?? "";
            }
        }

        public static string Mood(string mood)
        {
            switch (mood)
            {
                case "Bright": return Locale.Pick(mood, "Ярко");
                case "Dark": return Locale.Pick(mood, "Темно");
                case "Dreamy": return Locale.Pick(mood, "Сонно");
                case "Edgy": return Locale.Pick(mood, "Остро");
                case "Dusty": return Locale.Pick(mood, "Пыльно");
                case "Hypnotic": return Locale.Pick(mood, "Гипноз");
                case "Heavy": return Locale.Pick(mood, "Тяжело");
                case "Mechanical": return Locale.Pick(mood, "Механика");
                case "Acid": return Locale.Pick(mood, "Эйсид");
                case "Dense": return Locale.Pick(mood, "Плотно");
                case "Brutal": return Locale.Pick(mood, "Жестоко");
                case "Warm": return Locale.Pick(mood, "Тепло");
                case "Uneasy": return Locale.Pick(mood, "Тревожно");
                case "Critical": return Locale.Pick(mood, "Критично");
                case "Dry": return Locale.Pick(mood, "Сухо");
                case "Icy": return Locale.Pick(mood, "Ледяно");
                case "Hazy": return Locale.Pick(mood, "Мутновато");
                case "Rolling": return Locale.Pick(mood, "Катит");
                case "Tense": return Locale.Pick(mood, "Напряжённо");
                case "Prismatic": return Locale.Pick(mood, "Призма");
                case "Hollow": return Locale.Pick(mood, "Пусто");
                case "Urgent": return Locale.Pick(mood, "Срочно");
                case "Soft": return Locale.Pick(mood, "Мягко");
                case "Hard": return Locale.Pick(mood, "Жёстко");
                case "Crisp": return Locale.Pick(mood, "Чётко");
                case "Static": return Locale.Pick(mood, "Статика");
                case "Rigid": return Locale.Pick(mood, "Ровно");
                case "Airy": return Locale.Pick(mood, "Воздушно");
                case "Sly": return Locale.Pick(mood, "Хитро");
                case "Windy": return Locale.Pick(mood, "Ветрено");
                case "Open": return Locale.Pick(mood, "Открыто");
                case "Wide": return Locale.Pick(mood, "Широко");
                case "Choral": return Locale.Pick(mood, "Хорал");
                default: return mood ?? "";
            }
        }

        /// <summary>Player-facing name for a <c>ScoreKind</c> token. Unknown tokens pass through.</summary>
        public static string Score(string kind)
        {
            switch (kind)
            {
                case "CleanTransition": return Locale.Pick("Clean mix", "Чистый переход");
                case "MissedTransition": return Locale.Pick("Missed mix", "Срыв перехода");
                case "Drop": return Locale.Pick("Drop", "Дроп");
                case "BassConflict": return Locale.Pick("Bass clash", "Конфликт баса");
                case "Fuss": return Locale.Pick("Fuss", "Суета");
                case "PhraseDecay": return Locale.Pick("Phrase decay", "Спад фразы");
                case "StaleGroove": return Locale.Pick("Stale groove", "Застой");
                case "CueReadyHonor": return Locale.Pick("Cue honored", "Кью взят");
                case "LateLoad": return Locale.Pick("Late load", "Поздняя загрузка");
                case "DeadAir": return Locale.Pick("Dead air", "Тишина");
                case "HotSwapFumble": return Locale.Pick("Hot-swap fumble", "Срыв смены");
                case "CleanPrepTransition": return Locale.Pick("Prepped clean", "Чистый с подготовкой");
                case "FilterPhrase": return Locale.Pick("Filter phrase", "Фраза фильтра");
                case "StemPunch": return Locale.Pick("Stem punch", "Удар полосы");
                case "LoopSnap": return Locale.Pick("Loop snap", "Петля");
                case "PhraseStart": return Locale.Pick("Phrase start", "Старт фразы");
                case "BassHandoff": return Locale.Pick("Bass handoff", "Передача баса");
                case "LineLift": return Locale.Pick("Line lift", "Подъём линии");
                default: return kind ?? "";
            }
        }

        /// <summary>Scheduler fault tokens shown on the booth message line.</summary>
        public static string Fault(string reason)
        {
            switch (reason)
            {
                case "command-already-used": return Locale.Pick("command already used", "команда уже использована");
                case "deck-already-started": return Locale.Pick("deck already started", "дека уже запущена");
                case "boundary-in-the-past": return Locale.Pick("boundary already passed", "граница уже прошла");
                case "scheduled": return Locale.Pick("scheduled", "поставлено");
                case "AlreadyRunning": return Locale.Pick("already running", "уже играет");
                case "TimeInThePast": return Locale.Pick("time already passed", "время уже прошло");
                case "MissingClip": return Locale.Pick("missing audio", "нет звука");
                case "Started": return Locale.Pick("started", "запущено");
                default: return reason ?? "";
            }
        }
    }
}
