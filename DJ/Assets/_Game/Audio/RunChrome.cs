using System.Globalization;
using DeckRogue.Core;
using DeckRogue.Core.Run;

namespace DeckRogue.Audio
{
    /// <summary>
    /// Run strip in the language chosen in Settings. Act1 is the default night loop.
    /// </summary>
    public static class RunChrome
    {
        private static string L(string english, string russian)
        {
            return Locale.Pick(english, russian);
        }

        public static void Apply(ref BoothSnapshot snapshot, ClubReadout readout)
        {
            int hype = (int)System.Math.Round(readout.Hype);
            snapshot.HasRun = true;
            snapshot.Hype = hype;
            snapshot.TargetHype = (int)System.Math.Round(readout.TargetHype);
            snapshot.CrowdBand = hype >= 70 ? 2 : (hype >= 40 ? 1 : 0);
            snapshot.Venue = Venue(readout.ClubId);
            snapshot.ClubLookId = readout.ClubId;
            snapshot.GoalLabel = Goal(readout.Rule);
            snapshot.SetLabel = SetLine(readout);
            snapshot.ClockLabel = ClockLine(readout);
            snapshot.ShowRunBanner = readout.Phase == RunPhase.Result || readout.Phase == RunPhase.FinalResult;
            snapshot.RunStatus = snapshot.ShowRunBanner ? Outcome(readout) : "";
            snapshot.RunAction = Action(readout);
            snapshot.SecondaryRunAction = readout.Phase == RunPhase.FinalResult ? L("Again", "Ещё раз") : "";
        }

        /// <summary>
        /// Act1 overlay plus main chrome (venue / goal / clock / run button) from Act1Readout.
        /// </summary>
        public static void ApplyAct1(
            ref BoothSnapshot snapshot,
            Act1Readout core,
            bool cueReady,
            string lastScoreKind,
            int crateCount)
        {
            ApplyAct1(ref snapshot, Act1UiReadout.FromCore(core, cueReady, lastScoreKind, crateCount), core);
        }

        /// <summary>
        /// Act1 strip + main HasRun chrome so the booth is never empty during Act1.
        /// </summary>
        public static void ApplyAct1(ref BoothSnapshot snapshot, Act1UiReadout readout)
        {
            ApplyAct1(ref snapshot, readout, default(Act1Readout));
        }

        public static void ApplyAct1(ref BoothSnapshot snapshot, Act1UiReadout readout, Act1Readout core)
        {
            if (!readout.Present)
            {
                snapshot.HasAct1 = false;
                snapshot.Act1ClubId = "";
                snapshot.ClubLookId = "";
                snapshot.Act1Phase = "";
                snapshot.Act1Hype = "";
                snapshot.Act1CueReady = "";
                snapshot.Act1LastScoreKind = "";
                snapshot.Act1Debug = "";
                return;
            }

            snapshot.HasAct1 = true;
            snapshot.ClubLookId = readout.ClubId;
            string club = Venue(readout.ClubId);
            if (string.IsNullOrEmpty(club) || club == readout.ClubId)
                club = string.IsNullOrEmpty(readout.ClubId) ? "—" : readout.ClubId;
            if (readout.IsBoss)
                club += L(" · boss", " · босс");
            snapshot.Act1ClubId = club;
            snapshot.Act1Phase = Act1Phase(readout.Phase);
            snapshot.Act1Hype = L("Hype ", "Хайп ")
                + ((int)System.Math.Round(readout.Hype)).ToString(CultureInfo.InvariantCulture)
                + " / "
                + ((int)System.Math.Round(readout.TargetHype)).ToString(CultureInfo.InvariantCulture);
            snapshot.Act1CueReady = readout.CueReady ? L("CUE READY", "КЬЮ ГОТОВ") : L("cue —", "кью —");
            snapshot.Act1LastScoreKind = UiSpeech.Score(readout.LastScoreKind);
            snapshot.Act1Debug = L("club ", "клуб ")
                + readout.ClubIndex.ToString(CultureInfo.InvariantCulture)
                + L(" · crate ", " · ящик ")
                + readout.CrateCount.ToString(CultureInfo.InvariantCulture);

            // Main chrome from Act1 (not P0 ClubDirector).
            int hype = (int)System.Math.Round(readout.Hype);
            snapshot.HasRun = true;
            snapshot.Hype = hype;
            snapshot.TargetHype = (int)System.Math.Round(readout.TargetHype);
            snapshot.CrowdBand = hype >= 70 ? 2 : (hype >= 40 ? 1 : 0);
            snapshot.Venue = Venue(readout.ClubId);
            snapshot.GoalLabel = Act1BriefingGoal(readout.ClubId, readout.ClubIndex, readout.IsBoss);
            if (readout.Phase == RunPhase.PreClub && readout.ClubIndex > 0)
                snapshot.GoalLabel += Act1HeardTail(readout.ClubId, readout.IsBoss);
            snapshot.SetLabel = Act1SetLine(readout);
            snapshot.ClockLabel = Act1ClockLine(core, readout.Phase);
            snapshot.ShowRunBanner = readout.Phase == RunPhase.Result || readout.Phase == RunPhase.FinalResult;
            snapshot.RunStatus = snapshot.ShowRunBanner ? Act1Outcome(readout) : "";
            snapshot.RunAction = Act1Action(readout);
            snapshot.SecondaryRunAction = readout.Phase == RunPhase.FinalResult && readout.Outcome == SetOutcome.Win
                ? L("Again", "Ещё раз")
                : "";
        }

        public static string Venue(string clubId)
        {
            if (string.IsNullOrEmpty(clubId) || clubId == ClubDirector.NeonBasementId)
                return CampaignCatalog.DisplayName(Act1ClubIds.NeonBasement);
            string name = CampaignCatalog.DisplayName(clubId);
            return name;
        }

        /// <summary>
        /// GDD §3 briefing goals. Act1ClubDefinition has no BriefingGoal field yet.
        /// </summary>
        public static string Act1BriefingGoal(string clubId)
        {
            return Act1BriefingGoal(clubId, 0, false);
        }

        /// <summary>
        /// Opening club and bosses keep their flavor line. Later ordinary clubs win on the Hype number.
        /// The RoomDemand taste list is named on the door in both languages, including club 0 and bosses.
        /// </summary>
        public static string Act1BriefingGoal(string clubId, int clubIndex, bool isBoss)
        {
            string english;
            string russian;
            if (clubIndex > 0 && !isBoss)
            {
                if (clubId == Act1ClubIds.WarehousePulse)
                {
                    english = "Long lines — hit the Hype number on the clock";
                    russian = "Длинные очереди — добери хайп по часам";
                }
                else if (clubId == Act1ClubIds.BassFactory)
                {
                    english = "Heavy low end — hit the Hype number on the clock";
                    russian = "Тяжёлый низ — добери хайп по часам";
                }
                else if (clubId == Act1ClubIds.NeonBasement || clubId == ClubDirector.NeonBasementId)
                {
                    english = "Warm floor — hit the Hype number on the clock";
                    russian = "Тёплый пол — добери хайп по часам";
                }
                else
                {
                    english = "Hit the Hype number on the clock";
                    russian = "Добери хайп по часам";
                }
            }
            else if (clubId == Act1ClubIds.WarehousePulse)
            {
                english = "Long lines — keep B ready";
                russian = "Длинные очереди — держи B готовой";
            }
            else if (clubId == Act1ClubIds.BassFactory)
            {
                english = "Heavy low end, keep it clean";
                russian = "Тяжёлый низ, держи его чистым";
            }
            else if (clubId == Act1ClubIds.TheSignal)
            {
                english = "Midpoint 48 · land a drop";
                russian = "К середине 48 · сделай дроп";
            }
            else if (clubId == CampaignClubIds.TheStaticThrone)
            {
                english = "Midpoint 52 · two clean passes, at most one bass clash";
                russian = "К середине 52 · два чистых перехода, не больше одного конфликта басов";
            }
            else if (clubId == CampaignClubIds.FinalFestival)
            {
                english = "Midpoint 58 · clean on a listed genre · drop in the second half";
                russian = "К середине 58 · чистый переход в жанр зала · дроп во второй половине";
            }
            else if (clubId == Act1ClubIds.NeonBasement || clubId == ClubDirector.NeonBasementId)
            {
                english = "Warm floor, clean transitions";
                russian = "Тёплый пол, чистые переходы";
            }
            else
            {
                english = "Push Hype to the target";
                russian = "Добери хайп до цели";
            }

            return WithTaste(clubId, english, russian);
        }

        /// <summary>
        /// Canonical GenreFits ids lead the line so the taste is on the door. Same tokens in both languages.
        /// </summary>
        public static string FloorCallLine(FloorRequests call)
        {
            string count = call.Answers + "/" + call.Needed;
            switch (call.Current)
            {
                case FloorRequests.Ask.Space:
                    return count + L(" AIR ", " ВОЗДУХ ") + System.Math.Min(3, call.ProgressBars)
                        + L("/3 · mute LOW for 3 bars, or 2 one-bar breaks at different phrase bars",
                            "/3 · убери низ на 3 такта или дай 2 паузы по такту в разных местах фразы");
                case FloorRequests.Ask.Weave:
                    return count + L(" WEAVE ", " СПЛЕТИ ") + System.Math.Min(2, call.ProgressBars)
                        + L("/2 · blend 2 bars with one bass, or swap lows at 2 different phrase bars",
                            "/2 · своди 2 такта с одним басом или передай бас в двух разных местах фразы");
                case FloorRequests.Ask.Hold:
                    return count + L(" STAY ", " ДЕРЖИ ") + System.Math.Min(9, call.ProgressBars)
                        + L("/9 · lead 9 bars, cut/return bass; or blend 3 bars with one bass",
                            "/9 · веди 9 тактов со сбросом и возвратом баса или своди 3 такта с одним басом");
                default: return count + L(" · floor answered; take Hype to target", " · зал услышал; добери хайп");
            }
        }

        public static string LiveBoss(Act1RunDirector run)
        {
            string id = run.CurrentClub.Id;
            int gate = id == Act1ClubIds.TheSignal ? 48 : (id == CampaignClubIds.TheStaticThrone ? 52 : 58);
            string lockText = run.MidpointChecked
                ? (run.MidpointPassed ? L("Midpoint ✓", "Середина ✓") : L("Midpoint ×", "Середина ×"))
                : L("Midpoint ", "К середине ") + gate;
            if (id == CampaignClubIds.TheStaticThrone)
                return lockText + L(" · clean ", " · переходы ") + System.Math.Min(2, run.CleanMoves)
                    + L("/2 · clashes ", "/2 · конфликты ") + run.BassClashes + "/1";
            if (id == CampaignClubIds.FinalFestival)
                return lockText + (run.TasteMoves > 0 ? L(" · taste ✓", " · вкус ✓") : L(" · genre pass", " · переход в жанр"))
                    + (run.BossDropHeard ? L(" · drop ✓", " · дроп ✓") : L(" · late drop", " · дроп во 2-й половине"));
            return lockText + (run.BossDropHeard ? L(" · drop ✓", " · дроп ✓") : L(" · drop", " · дроп"))
                + (run.TasteMoves > 0 || run.CleanMoves >= 2 ? L(" · passes ✓", " · переходы ✓")
                    : L(" · taste or 2 passes", " · вкус или 2 перехода"));
        }

        private static string WithTaste(string clubId, string english, string russian)
        {
            string list = TasteList(clubId);
            if (list.Length == 0)
                return L(english, russian);
            return L(list + " · " + english, list + " · " + russian);
        }

        private static string TasteList(string clubId)
        {
            string[] genres = RoomDemand.Genres(clubId);
            if (genres == null || genres.Length == 0)
                return "";
            return string.Join(", ", genres);
        }

        /// <summary>
        /// Pre-club line after the opening club. A record the room knows is a bonus lift on ordinary nights.
        /// Bosses keep the heard-gate line.
        /// </summary>
        private static string Act1HeardTail(string clubId, bool isBoss)
        {
            if (isBoss)
            {
                if (clubId == Act1ClubIds.TheSignal)
                    return L(". Play a night record clean, or land two clean mixes.", ". Сыграй ночную пластинку чисто или посади два чистых микса.");
                return "";
            }

            if (clubId == Act1ClubIds.NeonBasement || clubId == ClubDirector.NeonBasementId)
                return L(". A house record the room knows is a bonus lift.", ". Хаус, который зал знает, даёт бонус.");
            if (clubId == Act1ClubIds.WarehousePulse)
                return L(". A warehouse line the room knows is a bonus lift.", ". Складская линия, которую зал знает, даёт бонус.");
            if (clubId == Act1ClubIds.BassFactory)
                return L(". A bass-tech record the room knows is a bonus lift.", ". Бас-тех, который зал знает, даёт бонус.");
            return L(". A record the room knows is a bonus lift.", ". Пластинка, которую зал знает, даёт бонус.");
        }

        private static string Act1Phase(RunPhase phase)
        {
            switch (phase)
            {
                case RunPhase.PreClub:
                    return L("Before the set", "До сета");
                case RunPhase.Performing:
                    return L("Live", "В эфире");
                case RunPhase.Result:
                    return L("Result", "Итог");
                case RunPhase.Reward:
                    return L("Reward", "Награда");
                case RunPhase.FinalResult:
                    return L("Night over", "Конец ночи");
                default:
                    return phase.ToString();
            }
        }

        private static string Act1SetLine(Act1UiReadout readout)
        {
            int number = readout.ClubIndex + 1;
            string text = L("club ", "клуб ") + number.ToString(CultureInfo.InvariantCulture) + "/"
                + Act1Route.ClubCount.ToString(CultureInfo.InvariantCulture);
            if (readout.IsBoss)
                text += L(" · boss", " · босс");
            if (readout.Phase == RunPhase.PreClub)
                return text + L(" · briefing", " · брифинг");
            if (readout.Phase == RunPhase.Performing)
                return text + L(" · live", " · эфир");
            if (readout.Phase == RunPhase.Reward)
                return text + L(" · reward", " · награда");
            return text;
        }

        private static string Act1ClockLine(Act1Readout core, RunPhase phase)
        {
            double remaining = core.RemainingSeconds;
            if (phase == RunPhase.PreClub)
                return L("set length ", "длина сета ") + Clock(remaining);
            if (phase == RunPhase.Performing)
                return L("left ", "осталось ") + Clock(remaining);
            return "";
        }

        private static string Act1Action(Act1UiReadout readout)
        {
            if (readout.Phase == RunPhase.PreClub)
                return L("Start set", "Начать сет");
            if (readout.Phase == RunPhase.Result)
                return L("Next", "Дальше");
            if (readout.Phase == RunPhase.Reward)
                return "";
            if (readout.Phase == RunPhase.FinalResult)
            {
                if (readout.Outcome == SetOutcome.Win)
                    return L("To the day", "В день");
                return L("From the top", "С начала");
            }
            return "";
        }

        private static string Act1Outcome(Act1UiReadout readout)
        {
            string lead;
            if (readout.Phase == RunPhase.FinalResult)
                lead = readout.Outcome == SetOutcome.Win ? L("Night cleared", "Ночь взята") : L("Defeat", "Поражение");
            else if (readout.Outcome == SetOutcome.Win)
                lead = L("Club cleared", "Клуб взят");
            else if (readout.Outcome == SetOutcome.Lose)
                lead = L("Defeat", "Поражение");
            else
                lead = L("Set over", "Сет окончен");

            string reason = Act1Reason(readout.ReasonId);
            if (reason.Length == 0)
                return lead + ".";
            return lead + ". " + char.ToUpperInvariant(reason[0]) + reason.Substring(1) + ".";
        }

        public static string Act1Reason(string reasonId)
        {
            if (LossFault.Of(reasonId) != LossFault.Kind.None)
                return LossFault.Line(reasonId);

            if (reasonId == Act1RunDirector.ReasonTargetMet)
                return L("crowd target hit", "цель зала взята");
            if (reasonId == Act1RunDirector.ReasonAct1Clear)
                return L("Signal broken — Act1 clear", "сигнал сломан — акт I закрыт");
            if (reasonId == Act1RunDirector.ReasonFloorCall)
                return L("the floor’s musical request went unanswered", "зал не услышал ответ на просьбу");
            if (reasonId == Act1RunDirector.ReasonTimeout)
                return L("time ran out before Hype hit the target", "время вышло, хайп не добрал цель");
            if (reasonId == Act1RunDirector.ReasonHypeFloor)
                return L("the floor went cold — Hype hit zero", "пол остыл — хайп упал в ноль");
            if (reasonId == Act1RunDirector.ReasonWarehouseRule)
                return L("Warehouse: need a B prep or no stale groove", "склад: нужна подготовка B, без застоя");
            if (reasonId == Act1RunDirector.ReasonBassRule)
                return L("Bass Factory: dirty low end or no clean transition", "фабрика: грязный низ или нет чистого перехода");
            if (reasonId == Act1RunDirector.ReasonSignalLock)
                return L("signal lock: Hype too low at mid-set", "замок сигнала: хайп слишком низок к середине");
            if (reasonId == Act1RunDirector.ReasonSignalSurge)
                return L("signal: no drop landed", "сигнал: не прозвучал дроп");
            if (reasonId == Act1RunDirector.ReasonSignalClear)
                return L("Signal broken — the night continues uptown", "сигнал сломан — ночь идёт в аптаун");
            if (reasonId == Act1RunDirector.ReasonThroneClear)
                return L("Throne taken — the city can hear you", "трон взят — город тебя слышит");
            if (reasonId == Act1RunDirector.ReasonCampaignClear)
                return L("the city has its nights back", "у города снова свои ночи");
            if (reasonId == Act1RunDirector.ReasonDreamStale)
                return L("dream lounge: the groove went stale", "лаунж: грув застоялся");
            if (reasonId == Act1RunDirector.ReasonRaveDrop)
                return L("rave district: need a drop and a clean", "рейв-район: нужен дроп и чистый");
            if (reasonId == Act1RunDirector.ReasonPierBass)
                return L("chrome pier: zero bass clashes", "пирс: ноль конфликтов баса");
            if (reasonId == Act1RunDirector.ReasonThroneLock)
                return L("throne: hype too low at mid-set", "трон: хайп слишком низок к середине");
            if (reasonId == Act1RunDirector.ReasonThroneSurge)
                return L("throne: two clean passes, at most one bass clash", "трон: два чистых перехода, не больше одного конфликта басов");
            if (reasonId == Act1RunDirector.ReasonCathedralEcho)
                return L("cathedral: need two taste cleans", "собор: нужны два чистых по вкусу зала");
            if (reasonId == Act1RunDirector.ReasonExchangeUnpaid)
                return L("exchange: drop without a dirty bass", "биржа: дроп без грязного баса");
            if (reasonId == Act1RunDirector.ReasonRelayLine)
                return L("relay: cue without going stale", "реле: кью без застоя");
            if (reasonId == Act1RunDirector.ReasonFestivalLock)
                return L("festival: hype too low at mid-set", "фестиваль: хайп слишком низок к середине");
            if (reasonId == Act1RunDirector.ReasonFestivalSurge)
                return L("festival: clean into a listed genre and land a second-half drop", "фестиваль: переход в жанр зала и дроп во второй половине");
            return Reason(reasonId);
        }

        public static string Goal(ClubRuleId rule)
        {
            switch (rule)
            {
                case ClubRuleId.MaintainEnergy:
                    return L("hold the energy", "держи энергию");
                case ClubRuleId.CleanDrop:
                    return L("land at least one clean drop", "посади хотя бы один чистый дроп");
                default:
                    return L("Push Hype to the target", "Добери хайп до цели");
            }
        }

        public static string Reason(string reasonId)
        {
            if (reasonId == ClubDirector.ReasonTargetMet)
                return L("crowd target hit", "цель зала взята");
            if (reasonId == ClubDirector.ReasonTimeout)
                return L("time ran out before Hype hit the target", "время вышло, хайп не добрал цель");
            if (reasonId == ClubDirector.ReasonHypeFloor)
                return L("the floor went cold — Hype stayed at zero for a phrase", "пол остыл — хайп держался на нуле целую фразу");
            if (reasonId == ClubDirector.ReasonCleanDropMissing)
                return L("no clean drop landed", "чистый дроп не сел");
            if (reasonId == ClubDirector.ReasonEnergyLost)
                return L("set energy collapsed", "энергия сета схлопнулась");
            return "";
        }

        private static string SetLine(ClubReadout readout)
        {
            int number = readout.SetIndex;
            int count = readout.SetCount > 0 ? readout.SetCount : ClubDirector.SetCount;
            if (number < 1)
                number = 1;
            string text = L("set ", "сет ") + number.ToString(CultureInfo.InvariantCulture)
                + "/" + count.ToString(CultureInfo.InvariantCulture);
            if (readout.Phase == RunPhase.PreClub)
                return text + L(" · not started", " · не начат");
            if (readout.Phase == RunPhase.Performing)
                return text + L(" · live", " · эфир");
            return text;
        }

        private static string ClockLine(ClubReadout readout)
        {
            if (readout.Phase == RunPhase.PreClub)
                return L("set length ", "длина сета ") + Clock(readout.RemainingSeconds);
            if (readout.Phase == RunPhase.Performing)
                return L("left ", "осталось ") + Clock(readout.RemainingSeconds);
            return "";
        }

        private static string Action(ClubReadout readout)
        {
            if (readout.Phase == RunPhase.PreClub)
                return L("Start set", "Начать сет");
            if (readout.Phase == RunPhase.Result)
                return L("Next set", "Следующий сет");
            if (readout.Phase == RunPhase.FinalResult)
                return L("Main menu", "В меню");
            return "";
        }

        private static string Outcome(ClubReadout readout)
        {
            string lead;
            if (readout.Phase == RunPhase.FinalResult)
                lead = readout.Outcome == SetOutcome.Win ? L("Run victory", "Ночь взята") : L("Defeat", "Поражение");
            else if (readout.Outcome == SetOutcome.Win)
                lead = L("Set victory", "Сет взят");
            else if (readout.Outcome == SetOutcome.Lose)
                lead = L("Defeat", "Поражение");
            else
                lead = L("Set over", "Сет окончен");

            string reason = Reason(readout.ReasonId);
            if (reason.Length == 0)
                return lead + ".";
            return lead + ". " + char.ToUpperInvariant(reason[0]) + reason.Substring(1) + ".";
        }

        private static string Clock(double seconds)
        {
            if (double.IsNaN(seconds) || seconds < 0d)
                seconds = 0d;
            int total = (int)System.Math.Round(seconds);
            int minutes = total / 60;
            int secs = total % 60;
            return minutes.ToString(CultureInfo.InvariantCulture)
                + ":" + secs.ToString("00", CultureInfo.InvariantCulture);
        }
    }
}
