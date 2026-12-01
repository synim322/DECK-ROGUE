using System;

namespace DeckRogue.Core
{
    /// <summary>
    /// Active UI language. English is the default. Settings writes "en" or "ru".
    /// Core stays free of Unity so booth copy and edit-mode tests share one switch.
    /// </summary>
    public static class Locale
    {
        public const string English = "en";
        public const string Russian = "ru";

        public static string Current { get; private set; } = English;

        public static bool IsRussian
        {
            get { return string.Equals(Current, Russian, StringComparison.OrdinalIgnoreCase); }
        }

        public static void Set(string language)
        {
            Current = string.Equals(language, Russian, StringComparison.OrdinalIgnoreCase)
                ? Russian
                : English;
        }

        /// <summary>English unless the player picked Russian. Empty Russian falls back to English.</summary>
        public static string Pick(string english, string russian)
        {
            if (IsRussian && !string.IsNullOrEmpty(russian))
                return russian;
            return english ?? "";
        }
    }
}
