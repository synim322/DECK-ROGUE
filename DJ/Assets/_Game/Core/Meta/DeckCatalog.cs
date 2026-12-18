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
        public const int FilterPrice = 60;
        public const int StemsPrice = 120;
        public const int LoopPrice = 180;
        public const int CuePrice = 260;
        public const int HardCutPrice = 340;
        public const int SpareLeashPrice = 40;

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
                    "Filter into phrase +4. The floor sways.",
                    "Фильтр в фразу +4. Зал качается.");

            if (id == StemsId)
                return Locale.Pick(
                    "Stem return / line lift +3. In-step dancing.",
                    "Возврат полосы / линии +3. Зал шагает.");

            if (id == LoopId)
                return Locale.Pick(
                    "Loop 1/2/4 bars +2. The floor crouches.",
                    "Петли 1/2/4 такта +2. Зал приседает.");

            if (id == CueId)
                return Locale.Pick(
                    "Cue request +3. Prepared pass +2. Hands answer.",
                    "Кью по запросу +3. Переход с кью +2. Руки волной.");

            if (id == HardCutId)
                return Locale.Pick(
                    "Phrase cut +8. All controls. Hands up.",
                    "Рез в фразу +8. Полный пульт. Руки вверх.");

            return "";
        }
    }
}
