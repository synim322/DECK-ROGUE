using DeckRogue.Core;

namespace DeckRogue.Core.Audio
{
    public enum TrackMood
    {
        None = 0,
        AmberBloom = 1,
        VoidStatic = 2,
        GlassRain = 3,
        RedlineSiren = 4,
        VelvetHush = 5,
        Hardline = 6,
        SaltChrome = 7,
        StaticCrown = 8,
        PrismChoir = 9,
        Ledger = 10,
        Skywire = 11,
        FestivalAnthem = 12
    }

    /// <summary>
    /// Reward-track auras and the one-line card copy. Hype shifts are a playtest hypothesis.
    /// </summary>
    public static class TrackAura
    {
        public const string AmberBloomId = "track_amber_bloom";
        public const string VoidStaticId = "track_void_static";
        public const string GlassRainId = "track_glass_rain";
        public const string RedlineSirenId = "track_redline_siren";
        public const string VelvetHushId = "track_velvet_hush";
        public const string HardlineYellowId = "track_hardline_yellow";
        public const string SaltChromeId = "track_salt_chrome";
        public const string PrismChoirId = "track_prism_choir";
        public const string NightLedgerId = "track_night_ledger";
        public const string SkywireId = "track_skywire";
        public const string StaticCrownId = "track_static_crown";
        public const string FestivalAnthemId = "track_festival_anthem";

        public static TrackMood MoodOf(string trackId)
        {
            if (trackId == AmberBloomId)
                return TrackMood.AmberBloom;
            if (trackId == VoidStaticId)
                return TrackMood.VoidStatic;
            if (trackId == GlassRainId)
                return TrackMood.GlassRain;
            if (trackId == RedlineSirenId)
                return TrackMood.RedlineSiren;
            if (trackId == VelvetHushId)
                return TrackMood.VelvetHush;
            if (trackId == HardlineYellowId)
                return TrackMood.Hardline;
            if (trackId == SaltChromeId)
                return TrackMood.SaltChrome;
            if (trackId == PrismChoirId)
                return TrackMood.PrismChoir;
            if (trackId == NightLedgerId)
                return TrackMood.Ledger;
            if (trackId == SkywireId)
                return TrackMood.Skywire;
            if (trackId == StaticCrownId)
                return TrackMood.StaticCrown;
            if (trackId == FestivalAnthemId)
                return TrackMood.FestivalAnthem;
            return TrackMood.None;
        }

        public static bool IsSpecial(string trackId)
        {
            return MoodOf(trackId) != TrackMood.None;
        }

        public static string CardBody(string trackId)
        {
            TrackMood mood = MoodOf(trackId);
            if (mood == TrackMood.AmberBloom)
                return Locale.Pick(
                    "One chair in the center while this record is louder.",
                    "Один стул в центре, пока эта пластинка громче.");
            if (mood == TrackMood.VoidStatic)
                return Locale.Pick(
                    "A column of smoke from floor to ceiling while this record is louder.",
                    "Столб дыма от пола до потолка, пока эта пластинка громче.");
            if (mood == TrackMood.GlassRain)
                return Locale.Pick(
                    "A wet sheet on the cables. A stream runs on the hit while this record is louder.",
                    "Мокрый лист на тросах. Струя сбегает в удар, пока эта пластинка громче.");
            if (mood == TrackMood.RedlineSiren)
                return Locale.Pick(
                    "A giraffe in a rented suit walks the aisle while this record is louder.",
                    "Жираф в прокатном костюме идёт по проходу, пока эта пластинка громче.");
            if (mood == TrackMood.VelvetHush)
                return Locale.Pick(
                    "A welding mask with no flash while this record is louder.",
                    "Сварочная маска без вспышки, пока эта пластинка громче.");
            if (mood == TrackMood.Hardline)
                return Locale.Pick(
                    "A courier with ice. The click marks the beat while this record is louder.",
                    "Курьер со льдом. Щелчок метит долю, пока эта пластинка громче.");
            if (mood == TrackMood.SaltChrome)
                return Locale.Pick(
                    "An empty coat at the cloakroom while this record is louder.",
                    "Пустое пальто у гардероба, пока эта пластинка громче.");
            if (mood == TrackMood.PrismChoir)
                return Locale.Pick(
                    "Buff: filter phrases pay +4 and loop snaps +3. Debuff: fuss hurts 4 more.",
                    "Плюс: фразы фильтра дают +4, петля +3. Минус: суета бьёт ещё на 4.");
            if (mood == TrackMood.Ledger)
                return Locale.Pick(
                    "Buff: a prepped clean pays +4. Debuff: a hot-swap fumble hurts 4 more.",
                    "Плюс: чистый с подготовкой даёт +4. Минус: срыв смены бьёт ещё на 4.");
            if (mood == TrackMood.Skywire)
                return Locale.Pick(
                    "Buff: line lifts pay +4 and phrase starts +2. Debuff: phrase decay hurts 3 more.",
                    "Плюс: подъём линии даёт +4, старт фразы +2. Минус: спад фразы бьёт ещё на 3.");
            if (mood == TrackMood.StaticCrown)
                return Locale.Pick(
                    "Buff: an honored cue pays +4. Debuff: a stale groove hurts 4 more, dead air 3 more.",
                    "Плюс: взятый кью даёт +4. Минус: застой бьёт ещё на 4, тишина ещё на 3.");
            if (mood == TrackMood.FestivalAnthem)
                return Locale.Pick(
                    "Buff: drops pay +4 and cleans +2. Debuff: a bass clash hurts 5 more.",
                    "Плюс: дропы дают +4, чистые +2. Минус: конфликт баса бьёт ещё на 5.");
            return "";
        }

        public static string ShortTag(string trackId)
        {
            TrackMood mood = MoodOf(trackId);
            if (mood == TrackMood.AmberBloom)
                return "BLOOM chair";
            if (mood == TrackMood.VoidStatic)
                return "STATIC smoke";
            if (mood == TrackMood.GlassRain)
                return "RAIN sheet";
            if (mood == TrackMood.RedlineSiren)
                return "SIREN giraffe";
            if (mood == TrackMood.VelvetHush)
                return "HUSH mask";
            if (mood == TrackMood.Hardline)
                return "HARD ice";
            if (mood == TrackMood.SaltChrome)
                return "SALT coat";
            if (mood == TrackMood.PrismChoir)
                return "PRISM +filter −fuss";
            if (mood == TrackMood.Ledger)
                return "LEDGER +prep −swap";
            if (mood == TrackMood.Skywire)
                return "WIRE +line −decay";
            if (mood == TrackMood.StaticCrown)
                return "CROWN +cue −stale";
            if (mood == TrackMood.FestivalAnthem)
                return "ANTHEM +drop −bass";
            return "";
        }
    }
}
