using System;
using System.Globalization;

namespace ClaudeMascot
{
    // Quiet time that the user asks for: no sound and no begging.
    internal static class FocusTime
    {
        private const int EveningHour = 18;
        // What the menu of a mascot offers for a meeting
        public static readonly string[] MeetingOptions = { "30 minutes", "1 hour", "2 hours" };

        // Lists what the menu offers
        // Input: local time
        // Output: names
        public static string[] Options(DateTime now)
        {
            return new[] { "30 minutes", "1 hour", now.Hour < EveningHour ? "Until " + EveningHour + ":00" : "Until midnight" };
        }

        // Works out the end of the quiet time
        // Input: place in Options, local time
        // Output: local time
        public static DateTime EndOf(int option, DateTime now)
        {
            if (option < 2)
            {
                return now.AddMinutes(option == 0 ? 30 : 60);
            }
            return now.Hour < EveningHour ? now.Date.AddHours(EveningHour) : now.Date.AddDays(1);
        }

        // Works out the end of a meeting
        // Input: place in MeetingOptions, local time
        // Output: local time
        public static DateTime MeetingEndOf(int option, DateTime now)
        {
            return now.AddMinutes(30 << option);
        }

        // Writes the end for a file
        // Input: local time
        // Output: text
        public static string ToText(DateTime end)
        {
            return end.ToString("s", CultureInfo.InvariantCulture);
        }

        // Reads what ToText wrote
        // Input: text
        // Output: local time, long ago when the text is damaged
        public static DateTime FromText(string text)
        {
            DateTime end;

            return DateTime.TryParseExact(text.Trim(), "s", CultureInfo.InvariantCulture, DateTimeStyles.None, out end) ? end : DateTime.MinValue;
        }
    }
}
