using DeckRogue.Core;

namespace DeckRogue.Core.Meta
{
    /// <summary>
    /// Hub shop. Decks stack. One purchase adds that deck's layer forever.
    /// Prices are flat coins, never a Hype percent.
    /// </summary>
    public static class DeckCatalog
    {
        public const string StarterId = "deck_starter";
        public const string FilterId = "deck_filter";
        public const string StemsId = "deck_stems";
        public const string LoopId = "deck_loop";
        public const string CueId = "deck_cue";
        public const string HardCutId = "deck_hardcut";
        public const string SpareLeashId = "gear_spare_leash";

        public const int StarterPrice = 0;
        public const int FilterPrice = 45;
        public const int StemsPrice = 55;
        public const int LoopPrice = 62;
        public const int CuePrice = 78;
        public const int HardCutPrice = 105;
        public const int SpareLeashPrice = 40;

        public static string DisplayName(string id)
        {
            if (id == FilterId) return Locale.Pick("Cut", "Срез");
            if (id == StemsId) return Locale.Pick("Strips", "Полосы");
            if (id == LoopId) return Locale.Pick("Latch", "Засов");
            if (id == CueId) return Locale.Pick("Ear", "Ухо");
            if (id == HardCutId) return Locale.Pick("Knife", "Нож");
            return Locale.Pick("Rough", "Черновая");
        }

        public static bool IsDeck(string id)
        {
            return id == StarterId
                || id == FilterId
                || id == StemsId
                || id == LoopId
                || id == CueId
                || id == HardCutId;
        }

        public static bool IsItem(string id)
        {
            return id == SpareLeashId;
        }

        public static bool TryGetPrice(string id, out int price)
        {
            if (id == StarterId)
            {
                price = StarterPrice;
                return true;
            }

            if (id == FilterId)
            {
                price = FilterPrice;
                return true;
            }

            if (id == StemsId)
            {
                price = StemsPrice;
                return true;
            }

            if (id == LoopId)
            {
                price = LoopPrice;
                return true;
            }

            if (id == CueId)
            {
                price = CuePrice;
                return true;
            }

            if (id == HardCutId)
            {
                price = HardCutPrice;
                return true;
            }

            if (id == SpareLeashId)
            {
                price = SpareLeashPrice;
                return true;
            }

            price = 0;
            return false;
        }

        /// <summary>
        /// Score events this deck already lets the player perform. Not a passive percent.
        /// Unknown ids, null, empty, and the spare leash say nothing.
        /// </summary>
        public static string BuffLine(string id)
        {
            if (id == StarterId)
                return Locale.Pick(
                    "Clean pass +8. Drop +12. Two basses \u22126.",
                    "Чистый переход +8. Дроп +12. Два баса \u22126.");

            if (id == FilterId)
                return Locale.Pick(
                    "Sweep the highs; reopen on a phrase +4.",
                    "Убери верх; открой фильтр в фразу +4.");

            if (id == StemsId)
                return Locale.Pick(
                    "Isolate drums or music; return a stem +3.",
                    "Оставь ударные или мелодию; верни слой +3.");

            if (id == LoopId)
                return Locale.Pick(
                    "Repeat 1/2/4 bars; 8 exits. Short loop +2.",
                    "Повтори 1/2/4 такта; 8 — выход. Петля +2.");

            if (id == CueId)
                return Locale.Pick(
                    "Reset the quiet deck on a bar. Prepared pass +2.",
                    "Верни тихую деку к началу в такт. Переход с кью +2.");

            if (id == HardCutId)
                return Locale.Pick(
                    "CUT: two chops on the tops, bass stays. Phrase cut +8.",
                    "CUT: два среза верхов, бас ровный. Рез в фразу +8.");

            return "";
        }
    }
}
