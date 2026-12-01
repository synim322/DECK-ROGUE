using DeckRogue.Core;

namespace DeckRogue.Core.Run
{
    /// <summary>Named crew who speak story beats across the campaign.</summary>
    public readonly struct CastMember
    {
        public CastMember(string id, string displayName, string role)
        {
            Id = id ?? "";
            DisplayName = displayName ?? "";
            Role = role ?? "";
        }

        public string Id { get; }
        public string DisplayName { get; }
        public string Role { get; }

        public string Badge =>
            string.IsNullOrEmpty(Role) ? DisplayName : DisplayName + " · " + CampaignCast.RoleName(Id, Role);
    }

    /// <summary>
    /// Campaign crew roster. Ids are stable; display strings are English to match shell copy.
    /// </summary>
    public static class CampaignCast
    {
        public static readonly CastMember Mira = new CastMember(
            "cast_mira_vance",
            "Mira Vance",
            "Promoter");

        public static readonly CastMember PlayerGhost = new CastMember(
            "cast_you",
            "You",
            "Guest DJ");

        public static readonly CastMember KidVoltage = new CastMember(
            "cast_kid_voltage",
            "Kid Voltage",
            "Rival DJ");

        public static readonly CastMember Nyx = new CastMember(
            "cast_nyx",
            "Nyx",
            "Warehouse tech");

        public static readonly CastMember Coil = new CastMember(
            "cast_coil",
            "Coil",
            "Bass Factory resident");

        public static readonly CastMember Antenna = new CastMember(
            "cast_the_antenna",
            "The Antenna",
            "Signal voice");

        public static readonly CastMember EchoVale = new CastMember(
            "cast_echo_vale",
            "Echo Vale",
            "Dream Lounge host");

        public static readonly CastMember Chrome = new CastMember(
            "cast_chrome",
            "Chrome",
            "Pier skipper");

        public static readonly CastMember StaticCrown = new CastMember(
            "cast_static_crown",
            "Static Crown",
            "Throne DJ");

        public static readonly CastMember GlassWarden = new CastMember(
            "cast_glass_warden",
            "Glass Warden",
            "Cathedral keeper");

        public static readonly CastMember Broker = new CastMember(
            "cast_broker",
            "The Broker",
            "Night Exchange");

        public static readonly CastMember Relay = new CastMember(
            "cast_relay",
            "Relay",
            "Rooftop runner");

        public static readonly CastMember FestivalChoir = new CastMember(
            "cast_festival_choir",
            "Festival Choir",
            "Citywide voice");

        public static string RoleName(string id, string english)
        {
            switch (id)
            {
                case "cast_mira_vance":
                    return Locale.Pick(english, "Промоутер");
                case "cast_you":
                    return Locale.Pick(english, "Гостевой диджей");
                case "cast_kid_voltage":
                    return Locale.Pick(english, "Соперник");
                case "cast_nyx":
                    return Locale.Pick(english, "Техник склада");
                case "cast_coil":
                    return Locale.Pick(english, "Резидент фабрики");
                case "cast_the_antenna":
                    return Locale.Pick(english, "Голос Сигнала");
                case "cast_echo_vale":
                    return Locale.Pick(english, "Хозяйка лаунжа");
                case "cast_chrome":
                    return Locale.Pick(english, "Шкипер пирса");
                case "cast_static_crown":
                    return Locale.Pick(english, "Диджей трона");
                case "cast_glass_warden":
                    return Locale.Pick(english, "Хранитель собора");
                case "cast_broker":
                    return Locale.Pick(english, "Ночная биржа");
                case "cast_relay":
                    return Locale.Pick(english, "Бегун по крышам");
                case "cast_festival_choir":
                    return Locale.Pick(english, "Голос города");
                default:
                    return english ?? "";
            }
        }

        public static CastMember[] All
        {
            get
            {
                return new[]
                {
                    Mira,
                    PlayerGhost,
                    KidVoltage,
                    Nyx,
                    Coil,
                    Antenna,
                    EchoVale,
                    Chrome,
                    StaticCrown,
                    GlassWarden,
                    Broker,
                    Relay,
                    FestivalChoir
                };
            }
        }
    }
}
