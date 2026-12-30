using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.Script.Serialization;

namespace ClaudeMascot
{
    // How much of its limits one account has used, in percent.
    internal class Usage
    {
        private static readonly TimeSpan Outdated = TimeSpan.FromHours(24);
        private static readonly TimeSpan ShortWindow = TimeSpan.FromHours(5);
        private static readonly TimeSpan LongWindow = TimeSpan.FromDays(7);
        private static readonly TimeSpan Fresh = TimeSpan.FromMinutes(30);
        private static readonly TimeSpan Recent = TimeSpan.FromHours(1);
        private static readonly TimeSpan LeastSpan = TimeSpan.FromMinutes(8);
        private static readonly TimeSpan Rounding = TimeSpan.FromMinutes(5);
        private const int Half = 50;
        private const int Little = 20;
        private static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        // Organization that pays; the same person can have several
        public string Org = "";
        public string Name = "";
        public double FiveHours;
        public double Week;

        // When the limits start again, null when unknown
        public DateTime? FiveHoursEnd;
        public DateTime? WeekEnd;
        public DateTime ReadAt;

        // When the 5 hours are used up if the work goes on like this, null when they last
        // until their end
        public DateTime? RunsOutAt;

        // Tells how much is left before a limit stops the work
        // Input: current time
        // Output: percent of the shorter limit, 0 when one is reached
        public int LeftAt(DateTime now)
        {
            return Math.Min(LeftOf(FiveHours, FiveHoursEnd, ShortWindow, now), LeftOf(Week, WeekEnd, LongWindow, now));
        }

        // Tells when the work will stop, as long as the numbers are fresh
        // Input: current time
        // Output: time, null when nothing is to fear or known
        public DateTime? ForecastAt(DateTime now)
        {
            return RunsOutAt > now && now - ReadAt <= Fresh && LeftAt(now) > 0 ? RunsOutAt : null;
        }

        // Tells how dark the cloud is
        // Input: current time
        // Output: 0 for a white one to 3 for the one of a reached limit
        public int GloomAt(DateTime now)
        {
            int left = LeftAt(now);
            DateTime? end = ForecastAt(now);

            if (left == 0)
            {
                return 3;
            }
            if (left < Little || end - now <= Recent)
            {
                return 2;
            }
            return left < Half || end != null ? 1 : 0;
        }

        // Works out from the last hour when the 5 hours will be used up
        // Input: usages of one account, oldest first
        // Output: time, null when they last until their end or too little is known
        public static DateTime? Forecast(List<Usage> samples)
        {
            // The number only falls when new hours begin.
            List<Usage> window = samples.Skip(Enumerable.Range(1, Math.Max(0, samples.Count - 1)).LastOrDefault(i => samples[i].FiveHours < samples[i - 1].FiveHours)).ToList();
            Usage last = window.LastOrDefault();
            Usage first;
            DateTime end;
            double hours;

            window.RemoveAll(sample => last.ReadAt - sample.ReadAt > ShortWindow);
            first = window.FirstOrDefault(sample => last.ReadAt - sample.ReadAt <= Recent);
            if (last == null || last.ReadAt - first.ReadAt < LeastSpan || last.FiveHours <= first.FiveHours || last.FiveHours >= 100)
            {
                return null;
            }
            // The app does not tell the end, but the hours began before their first use.
            end = last.FiveHoursEnd ?? window.First(sample => sample.FiveHours > 0).ReadAt + ShortWindow;
            hours = (100 - last.FiveHours) * (last.ReadAt - first.ReadAt).TotalHours / (last.FiveHours - first.FiveHours);
            return hours < (end - last.ReadAt).TotalHours ? last.ReadAt.AddHours(hours) : (DateTime?)null;
        }

        // Describes both limits
        // Input: current time
        // Output: text
        public string Describe(DateTime now)
        {
            int hours = LeftOf(FiveHours, FiveHoursEnd, ShortWindow, now);
            int week = LeftOf(Week, WeekEnd, LongWindow, now);
            DateTime? end = week == 0 ? WeekEnd : FiveHoursEnd;

            if (LeftAt(now) == 0)
            {
                return Name + ": limit reached" + (end == null ? "" : ", back at " + TimeOf(end.Value, week == 0));
            }
            return Name + ": " + hours + "% left" + (FiveHoursEnd > now ? " until " + TimeOf(FiveHoursEnd.Value, false) : "") + (ForecastAt(now) == null ? "" : ", out at about " + TimeOf(Rounded(RunsOutAt.Value), false)) + ", week " + week + "%";
        }

        // Names the account and its numbers in a few words
        // Input: current time
        // Output: text
        public string Title(DateTime now)
        {
            DateTime? end = LeftOf(Week, WeekEnd, LongWindow, now) == 0 ? WeekEnd : FiveHoursEnd;

            if (LeftAt(now) == 0)
            {
                return Name + ": " + (end == null ? "limit reached" : "back at " + TimeOf(end.Value, end == WeekEnd));
            }
            return Name + ": " + LeftOf(FiveHours, FiveHoursEnd, ShortWindow, now) + "%" + (ForecastAt(now) == null ? "" : ", out ~" + TimeOf(Rounded(RunsOutAt.Value), false)) + ", week " + LeftOf(Week, WeekEnd, LongWindow, now) + "%";
        }

        // Works out what is left of one limit, which is new after its end
        // Input: used percent, end or null, longest time until then, current time
        // Output: percent
        private int LeftOf(double used, DateTime? end, TimeSpan window, DateTime now)
        {
            return now >= (end ?? ReadAt + window) ? 100 : Math.Max(0, Math.Min(100, 100 - (int)Math.Round(used)));
        }

        // Rounds a time, because a forecast is not exact
        // Input: time
        // Output: time
        private static DateTime Rounded(DateTime time)
        {
            return new DateTime((time.Ticks + Rounding.Ticks / 2) / Rounding.Ticks * Rounding.Ticks, time.Kind);
        }

        // Writes a time as the user reads it
        // Input: time, whether the day matters
        // Output: text
        private static string TimeOf(DateTime time, bool isFar)
        {
            return time.ToLocalTime().ToString(isFar ? "MMM d, HH:mm" : "HH:mm", CultureInfo.InvariantCulture);
        }

        // Makes a name of a mail address, which is never shown itself
        // Input: address
        // Output: its part before the @
        public static string NameOf(string address)
        {
            return address.Split('@')[0];
        }

        // Reads what Claude Code keeps about the account it is signed in to
        // Input: text of .claude.json
        // Output: usage, null when it is not known
        public static Usage FromLogin(string json)
        {
            // shortcut: this file is not documented; if its format changes, the cloud of
            // this account stays away.
            Dictionary<string, object> all = Parse(json);
            Dictionary<string, object> account = PartOf(all, "oauthAccount");
            Dictionary<string, object> saved = PartOf(all, "cachedUsageUtilization");
            Dictionary<string, object> limits = PartOf(saved, "utilization");
            string name = HookEvent.Read(account, "displayName");

            if (limits.Count == 0 || HookEvent.Read(account, "accountUuid") != HookEvent.Read(saved, "accountUuid"))
            {
                return null;
            }
            return new Usage
            {
                Org = HookEvent.Read(account, "organizationUuid"),
                Name = name != "" ? name : NameOf(HookEvent.Read(account, "emailAddress")),
                FiveHours = Number(PartOf(limits, "five_hour"), "utilization"),
                Week = Number(PartOf(limits, "seven_day"), "utilization"),
                FiveHoursEnd = EndOf(PartOf(limits, "five_hour")),
                WeekEnd = EndOf(PartOf(limits, "seven_day")),
                ReadAt = Epoch.AddMilliseconds(Number(saved, "fetchedAtMs")),
            };
        }

        // Reads the history that the Claude desktop app keeps, one entry each 15 minutes
        // Input: text of plan-usage-history.json
        // Output: latest usage of each organization
        public static List<Usage> FromDesktop(string json)
        {
            object[] samples = HookEvent.ReadPart(Parse(json), "samples") as object[] ?? new object[0];

            return samples.OfType<Dictionary<string, object>>()
                .GroupBy(sample => HookEvent.Read(sample, "org"))
                .Select(group => group.Select(sample => new Usage { Org = HookEvent.Read(sample, "org"), Name = "Claude app", FiveHours = Number(PartOf(sample, "u"), "fh"), Week = Number(PartOf(sample, "u"), "sd"), ReadAt = Epoch.AddMilliseconds(Number(sample, "t")) }).OrderBy(usage => usage.ReadAt).ToList())
                .Select(all => WithForecast(all))
                .ToList();
        }

        // Gives the latest numbers of an account a forecast
        // Input: usages of one account, oldest first, at least one
        // Output: the last one
        public static Usage WithForecast(List<Usage> samples)
        {
            samples.Last().RunsOutAt = Forecast(samples);
            return samples.Last();
        }

        // Keeps the latest news of each organization
        // Input: usages of all sources, current time
        // Output: usages, always in the same order
        public static List<Usage> Merge(List<Usage> all, DateTime now)
        {
            return all.Where(usage => now - usage.ReadAt <= Outdated)
                .GroupBy(usage => usage.Org)
                .Select(group => group.OrderBy(usage => usage.ReadAt).Last())
                .OrderBy(usage => usage.Org, StringComparer.Ordinal)
                .ToList();
        }

        // Gives each usage to one mascot of its organization
        // Input: sessions to show, usages, organization that Claude Code is signed in to
        // Output: usages without a mascot, which stay in the sky
        public static List<Usage> Settle(List<Status> shown, List<Usage> all, string login)
        {
            List<Usage> free = new List<Usage>();
            Status owner;

            foreach (Usage usage in all)
            {
                owner = shown.FirstOrDefault(status => status.Folder != "" && !status.IsLetter && !status.IsCloud && (status.Org == "" ? login : status.Org) == usage.Org);
                if (owner == null)
                {
                    free.Add(usage);
                }
                else
                {
                    owner.Usage = usage;
                }
            }
            return free;
        }

        // Reads JSON
        // Input: text
        // Output: fields, none when the text is damaged
        private static Dictionary<string, object> Parse(string json)
        {
            try
            {
                return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(json) as Dictionary<string, object> ?? new Dictionary<string, object>();
            }
            catch (ArgumentException)
            {
                return new Dictionary<string, object>();
            }
            catch (InvalidOperationException)
            {
                return new Dictionary<string, object>();
            }
        }

        // Reads a group of fields
        // Input: fields, name
        // Output: fields, none when missing
        private static Dictionary<string, object> PartOf(Dictionary<string, object> fields, string name)
        {
            return HookEvent.ReadPart(fields, name) as Dictionary<string, object> ?? new Dictionary<string, object>();
        }

        // Reads a number
        // Input: fields, name
        // Output: number, 0 when missing
        private static double Number(Dictionary<string, object> fields, string name)
        {
            object value = HookEvent.ReadPart(fields, name);

            return value is int || value is long || value is decimal || value is double ? Convert.ToDouble(value, CultureInfo.InvariantCulture) : 0;
        }

        // Reads when a limit starts again
        // Input: fields of the limit
        // Output: time, null when unknown
        private static DateTime? EndOf(Dictionary<string, object> limit)
        {
            DateTime end;

            return DateTime.TryParse(HookEvent.Read(limit, "resets_at"), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out end) ? end : (DateTime?)null;
        }
    }
}
