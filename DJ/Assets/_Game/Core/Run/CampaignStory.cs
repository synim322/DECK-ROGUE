using System;
using DeckRogue.Core;

namespace DeckRogue.Core.Run
{
    /// <summary>One readable story page / club-transition beat.</summary>
    public readonly struct StoryBeat
    {
        public StoryBeat(string title, string speakerBadge, string body)
        {
            Title = title ?? "";
            SpeakerBadge = speakerBadge ?? "";
            Body = body ?? "";
        }

        public string Title { get; }
        public string SpeakerBadge { get; }
        public string Body { get; }

        public bool IsEmpty =>
            string.IsNullOrEmpty(Title) && string.IsNullOrEmpty(Body);
    }

    /// <summary>
    /// Campaign plot + dialogue. Intro at launch; per-club beats on every PreClub transition.
    /// </summary>
    public static class CampaignStory
    {
        public static StoryBeat[] IntroPages
        {
            get { return BuildIntro(); }
        }

        private static StoryBeat[] BuildIntro()
        {
            return new[]
            {
                new StoryBeat(
                    "DECK//ROGUE",
                    CampaignCast.Mira.Badge,
                    Locale.Pick(
                        "The city used to have a thousand nights.\n"
                        + "Now one broadcast — The Signal — flattens every floor into the same sterile loop.\n"
                        + "Crowds still dance. They just don't choose.",
                        "У города была тысяча ночей.\n"
                        + "Теперь один эфир — Сигнал — плющит каждый зал в одну стерильную петлю.\n"
                        + "Толпа всё ещё танцует. Она просто больше не выбирает.")),
                new StoryBeat(
                    Locale.Pick("The Offer", "Предложение"),
                    CampaignCast.Mira.Badge,
                    Locale.Pick(
                        "I'm Mira Vance. I book the rooms that still fight.\n"
                        + "You bring a crate, two decks, and a spine.\n"
                        + "We take the circuit back — club by club, act by act.",
                        "Я Мира Вэнс. Я беру залы, которые ещё держатся.\n"
                        + "Ты приносишь ящик, две деки и хребет.\n"
                        + "Мы забираем контур — клуб за клубом, акт за актом.")),
                new StoryBeat(
                    Locale.Pick("Three Acts", "Три акта"),
                    CampaignCast.KidVoltage.Badge,
                    Locale.Pick(
                        "Kid Voltage here — don't trip over my name on the flyer.\n"
                        + "Act I: Basement Circuit → The Signal.\n"
                        + "Act II: Uptown Frequency → Static Throne.\n"
                        + "Act III: Citywide Broadcast → Final Festival.\n"
                        + "Win the room or the night ends. Simple.\n"
                        + "Twelve rooms, three bosses — you only go home after the Festival.",
                        "Кид Вольтаж на проводе — не споткнись о моё имя на афише.\n"
                        + "Акт I: Подвальный контур → Сигнал.\n"
                        + "Акт II: Частота аптауна → Трон статики.\n"
                        + "Акт III: Городской эфир → Финальный фестиваль.\n"
                        + "Зал берёшь ты — или ночь кончается. Просто.\n"
                        + "Двенадцать комнат, три босса — домой только после Фестиваля.")),
                new StoryBeat(
                    Locale.Pick("Your Crew", "Твоя команда"),
                    CampaignCast.Mira.Badge,
                    Locale.Pick(
                        "Nyx runs Warehouse doors. Coil owns the low end at Bass Factory.\n"
                        + "Echo Vale, Chrome, the Broker, Relay — they'll find you when the acts open.\n"
                        + "Tonight we start underground. Read the room. Mix like it matters.",
                        "Никс держит двери Склада. Койл владеет низом на Басовой фабрике.\n"
                        + "Эхо Вейл, Хром, Брокер, Реле — найдут тебя, когда откроются акты.\n"
                        + "Сегодня начинаем под землёй. Читай зал. Своди так, будто это важно."))
            };
        }

        /// <summary>
        /// Story shown when a club opens (PreClub). Keyed by club id; Act1 is fully written.
        /// </summary>
        public static StoryBeat ForClubEntry(string clubId, int clubIndex, bool isBoss)
        {
            if (string.IsNullOrEmpty(clubId))
                return default(StoryBeat);

            string place = CampaignCatalog.DisplayName(clubId);
            string slot = isBoss
                ? Locale.Pick("BOSS", "БОСС")
                : Locale.Pick("Club ", "Клуб ") + (clubIndex + 1);

            if (clubId == Act1ClubIds.NeonBasement)
            {
                return new StoryBeat(
                    slot + " — " + place,
                    CampaignCast.Mira.Badge,
                    Locale.Pick(
                        "Warm lights. Soft crowd. First clean transitions — prove you can hold a room.\n"
                        + "Kid Voltage is already posting that you'll choke on the drop.\n"
                        + "Ignore the chat. Feed the floor.",
                        "Тёплый свет. Мягкая толпа. Первые чистые переходы — покажи, что держишь зал.\n"
                        + "Кид Вольтаж уже пишет, что ты задохнёшься на дропе.\n"
                        + "Не читай чат. Корми пол."));
            }

            if (clubId == Act1ClubIds.WarehousePulse)
            {
                return new StoryBeat(
                    slot + " — " + place,
                    CampaignCast.Nyx.Badge,
                    Locale.Pick(
                        "Long lines outside. Longer phrases inside.\n"
                        + "Keep the next record ready. Same sound too often, and the back row stops dancing.\n"
                        + "Mira says the Signal is listening through the fog machines. Don't give it a boring night.",
                        "Снаружи длинные очереди. Внутри — длинные фразы.\n"
                        + "Держи следующую пластинку наготове. Повторишь один ход лишний раз, и задний ряд замрёт.\n"
                        + "Мира говорит, Сигнал слушает через дым-машины. Не отдавай ему скучную ночь."));
            }

            if (clubId == Act1ClubIds.BassFactory)
            {
                return new StoryBeat(
                    slot + " — " + place,
                    CampaignCast.Coil.Badge,
                    Locale.Pick(
                        "We like it heavy. We hate it dirty.\n"
                        + "One bass conflict too many and the foundry goes cold.\n"
                        + "Give me clean low end and at least one honest transition — then we talk about Act II.",
                        "Нам нужно тяжело. Грязь мы не терпим.\n"
                        + "Лишний конфликт баса — и цех стынет.\n"
                        + "Дай чистый низ и хотя бы один честный переход. Тогда поговорим про акт II."));
            }

            if (clubId == Act1ClubIds.TheSignal)
            {
                return new StoryBeat(
                    Locale.Pick("BOSS", "БОСС") + " — " + place,
                    CampaignCast.Antenna.Badge,
                    Locale.Pick(
                        "You climbed the basement circuit. Cute.\n"
                        + "I need 48 by halfway. Land a drop; give me one pass into my sound, or two clean passes.\n"
                        + "Fail, and every club you touched goes back to my loop.\n"
                        + "Mira: \"Take the booth. Break the carrier.\"",
                        "Ты поднялся по подвальному контуру. Мило.\n"
                        + "К середине набери 48. Сделай дроп и один переход в мой жанр или два чистых перехода.\n"
                        + "Сорвёшься — и каждый клуб, которого ты коснулся, снова в моей петле.\n"
                        + "Мира: «Займи пульт. Сломай носитель»."));
            }

            if (clubId == CampaignClubIds.DreamLounge)
            {
                return new StoryBeat(
                    slot + " — " + place,
                    CampaignCast.EchoVale.Badge,
                    Locale.Pick(
                        "Soft dusk, soft pads — don't mistake quiet for weak.\n"
                        + "Don't let the groove go stale. A flat floor fails this room.\n"
                        + "The Signal's echo still hums in the velvet. Keep the night breathing.",
                        "Мягкие сумерки, мягкие пэды — не путай тишину со слабостью.\n"
                        + "Не дай груву застояться. Плоский пол этот зал не берёт.\n"
                        + "Эхо Сигнала ещё гудит в бархате. Пусть ночь дышит."));
            }

            if (clubId == CampaignClubIds.RaveDistrict)
            {
                return new StoryBeat(
                    slot + " — " + place,
                    CampaignCast.KidVoltage.Badge,
                    Locale.Pick(
                        "Yellow and blue down the block. Hard floor. No mercy, no strobe lecture.\n"
                        + "They love a drop and a clean transition. Let the room tell you which it wants next.\n"
                        + "I'm already on the next flyer if this room goes quiet.",
                        "Жёлтый и синий по кварталу. Жёсткий пол. Без пощады и без лекции про строб.\n"
                        + "Они любят дропы и чистые переходы. По танцам поймёшь, что нужно сейчас.\n"
                        + "Если зал затихнет, я уже на следующей афише."));
            }

            if (clubId == CampaignClubIds.ChromePier)
            {
                return new StoryBeat(
                    slot + " — " + place,
                    CampaignCast.Chrome.Badge,
                    Locale.Pick(
                        "Salt on the faders. Chrome under the lights.\n"
                        + "Zero bass clashes, and one clean transition — dirty low end sinks the pier.\n"
                        + "Keep the set moving. The water doesn't wait.",
                        "Соль на фейдерах. Хром под светом.\n"
                        + "Ноль конфликтов баса и один чистый переход — грязный низ топит пирс.\n"
                        + "Держи сет в движении. Вода не ждёт."));
            }

            if (clubId == CampaignClubIds.TheStaticThrone)
            {
                return new StoryBeat(
                    Locale.Pick("BOSS", "БОСС") + " — " + place,
                    CampaignCast.StaticCrown.Badge,
                    Locale.Pick(
                        "Uptown ends here. Sit the throne or become static yourself.\n"
                        + "Hold 52 by halfway. Trade the decks cleanly twice. One bass clash I forgive. Two I remember.\n"
                        + "Mira only opens Act III if this room bows.",
                        "Аптаун кончается здесь. Сядь на трон — или сам стань статикой.\n"
                        + "К середине набери 52. Дважды чисто передай звук с деки на деку. Один конфликт басов прощу. Два запомню.\n"
                        + "Мира откроет акт III, только если эта комната склонится."));
            }

            if (clubId == CampaignClubIds.GlassCathedral)
            {
                return new StoryBeat(
                    slot + " — " + place,
                    CampaignCast.GlassWarden.Badge,
                    Locale.Pick(
                        "Light through glass. Act III opens — no more hiding in basements.\n"
                        + "Hear this room's own taste twice: two clean transitions, on a record that fits these walls.\n"
                        + "Every mix echoes up the city. Miss the second and the doors stay shut.",
                        "Свет сквозь стекло. Акт III открыт — в подвалах больше не спрячешься.\n"
                        + "Услышь вкус этой комнаты дважды: два чистых перехода, на пластинке, которая этим стенам идёт.\n"
                        + "Каждый микс уходит эхом в город. Промахнёшься во втором — двери останутся закрыты."));
            }

            if (clubId == CampaignClubIds.NightExchange)
            {
                return new StoryBeat(
                    slot + " — " + place,
                    CampaignCast.Broker.Badge,
                    Locale.Pick(
                        "Records change hands faster than favors.\n"
                        + "Land a drop. Don't dirty the bass more than once — a second clash kills the deal.\n"
                        + "Play what you can defend. The Exchange remembers.",
                        "Пластинки меняют руки быстрее, чем услуги.\n"
                        + "Посади дроп. Не грязни бас больше одного раза — второй конфликт убивает сделку.\n"
                        + "Играй то, что можешь защитить. Биржа помнит."));
            }

            if (clubId == CampaignClubIds.RoofRelay)
            {
                return new StoryBeat(
                    slot + " — " + place,
                    CampaignCast.Relay.Badge,
                    Locale.Pick(
                        "Antennas on the skyline. Wind in the cables.\n"
                        + "Land an honored cue, and don't go stale — dead air dies on this roof.\n"
                        + "Hold that line. Then the Festival hears everything.",
                        "Антенны на силуэте города. Ветер в кабелях.\n"
                        + "Возьми кью и не застаивайся — мёртвый эфир на этой крыше умирает сразу.\n"
                        + "Держи линию. Потом Фестиваль слышит всё."));
            }

            if (clubId == CampaignClubIds.FinalFestival)
            {
                return new StoryBeat(
                    Locale.Pick("BOSS", "БОСС") + " — " + place,
                    CampaignCast.FestivalChoir.Badge,
                    Locale.Pick(
                        "Last booth. The whole city on one PA.\n"
                        + "Hold 58 by halfway. Give us a clean pass into a genre we know. Save a drop for the second half.\n"
                        + "Win and the nights are free. Lose and you become another carrier.\n"
                        + "Mira: \"This is the last booth. Make it count.\"",
                        "Последний пульт. Весь город на одном звуке.\n"
                        + "К середине набери 58. Чисто сведи в жанр, который город знает. Оставь дроп на вторую половину.\n"
                        + "Победишь — ночи свободны. Проиграешь — станешь ещё одним носителем.\n"
                        + "Мира: «Это последний пульт. Сделай так, чтобы считалось»."));
            }

            return new StoryBeat(
                slot + " — " + place,
                CampaignCast.Mira.Badge,
                Locale.Pick(
                    "New floor. Same rule: the crowd decides if you walk out.",
                    "Новый пол. То же правило: толпа решает, выйдешь ли ты."));
        }

        /// <summary>Short plot synopsis for docs / debug.</summary>
        public static string PlotSynopsis()
        {
            return Locale.Pick(
                "The Signal flattens the city's nights into one sterile broadcast. "
                + "Promoter Mira Vance recruits you to reclaim three acts: "
                + "Basement Circuit (The Signal), Uptown Frequency (Static Throne), "
                + "and Citywide Broadcast (Final Festival). "
                + "Rival Kid Voltage, club residents, and boss voices push each transition. "
                + "Win rooms by crowd reaction — not by a health bar.",
                "Сигнал плющит ночи города в один стерильный эфир. "
                + "Промоутер Мира Вэнс берёт тебя вернуть три акта: "
                + "Подвальный контур (Сигнал), Частота аптауна (Трон статики) "
                + "и Городской эфир (Финальный фестиваль). "
                + "Соперник Кид Вольтаж, резиденты и голоса боссов толкают каждый переход. "
                + "Зал берётся реакцией толпы — не полоской здоровья.");
        }
    }
}
