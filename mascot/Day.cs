using System;
using System.Globalization;

namespace ClaudeMascot
{
    // What Claude did on one day, all sessions together.
    internal class Day
    {
        public DateTime Date = DateTime.MinValue;
        public int Turns = 0;
        public TimeSpan Worked = TimeSpan.Zero;
        public TimeSpan Waited = TimeSpan.Zero;

        // Describes the day in one line
        // Input: none
        // Output: text
        public string Describe()
        {
            return string.Format("Today: {0} {1}, worked {2}, waited for you {3}", Turns, Turns == 1 ? "turn" : "turns", MascotArt.Describe(Worked), MascotArt.Describe(Waited));
        }

        // Writes the day as one line for a file
        // Input: none
        // Output: text
        public string ToText()
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:yyyy-MM-dd} {1} {2} {3}", Date, Turns, (long)Worked.TotalSeconds, (long)Waited.TotalSeconds);
        }

        // Reads what ToText wrote
        // Input: text
        // Output: day, an empty one when the text is damaged
        public static Day FromText(string text)
        {
            string[] parts = text.Trim().Split(' ');
            DateTime date;
            int turns;
            int worked;
            int waited;

            if (parts.Length != 4
                || !DateTime.TryParseExact(parts[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date)
                || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out turns)
                || !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out worked)
                || !int.TryParse(parts[3], NumberStyles.None, CultureInfo.InvariantCulture, out waited))
            {
                return new Day();
            }
            return new Day { Date = date, Turns = turns, Worked = TimeSpan.FromSeconds(worked), Waited = TimeSpan.FromSeconds(waited) };
        }
    }
}
