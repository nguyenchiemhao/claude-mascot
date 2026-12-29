using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Web.Script.Serialization;

namespace ClaudeMascot
{
    internal enum Weather
    {
        Clear,
        Cloudy,
        Fog,
        Rain,
        Storm,
        Snow,
    }

    internal enum Season
    {
        Winter,
        Spring,
        Summer,
        Autumn,
    }

    internal enum Holiday
    {
        None,
        NewYear,
        Tet,
        Valentine,
        National,
        MidAutumn,
        Halloween,
        Christmas,
    }

    // What the mascot wears or holds because of the weather.
    [Flags]
    internal enum Gear
    {
        None = 0,
        Umbrella = 1,
        Scarf = 2,
        Shades = 4,
    }

    // The weather that the service has reported for a city.
    internal class WeatherReport
    {
        // Places that the user can choose, as latitude and longitude
        private static readonly Dictionary<string, string> Places = new Dictionary<string, string>
        {
            { "Hanoi", "latitude=21.03&longitude=105.85" },
            { "Da Nang", "latitude=16.07&longitude=108.22" },
            { "Ho Chi Minh City", "latitude=10.82&longitude=106.63" },
            { "Singapore", "latitude=1.29&longitude=103.85" },
            { "Tokyo", "latitude=35.69&longitude=139.69" },
            { "London", "latitude=51.51&longitude=-0.13" },
            { "New York", "latitude=40.71&longitude=-74.01" },
        };

        public Weather Weather;
        public int Temperature;

        // Sunrise in the time of this PC and the length of the day, null when unknown
        public TimeSpan? Sunrise;
        public TimeSpan? DayLength;

        // Builds the address that reports the weather of a city
        // Input: city
        // Output: address, empty for an unknown city
        public static string UrlFor(string city)
        {
            return Places.ContainsKey(city) ? UrlForPlace(Places[city]) : "";
        }

        // Builds the address that reports the weather of a place. One decimal is about
        // 10 km: enough for the weather, and it does not tell where the user lives.
        // Input: latitude and longitude
        // Output: address
        public static string UrlFor(double latitude, double longitude)
        {
            return UrlForPlace(string.Format(CultureInfo.InvariantCulture, "latitude={0:0.0}&longitude={1:0.0}", latitude, longitude));
        }

        // Builds the address of the weather service
        // Input: latitude and longitude as text
        // Output: address
        private static string UrlForPlace(string place)
        {
            return "https://api.open-meteo.com/v1/forecast?" + place + "&current=temperature_2m,weather_code&daily=sunrise,sunset&forecast_days=1&timeformat=unixtime";
        }

        // Reads the answer of the service
        // Input: JSON text
        // Output: report, or null when the text is damaged
        public static WeatherReport FromJson(string json)
        {
            Dictionary<string, object> answer;
            Dictionary<string, object> current;
            object value;
            object code;
            object temperature;
            WeatherReport report;

            try
            {
                answer = new JavaScriptSerializer().DeserializeObject(json) as Dictionary<string, object>;
            }
            catch (ArgumentException)
            {
                return null;
            }
            catch (InvalidOperationException)
            {
                return null;
            }
            if (answer == null || !answer.TryGetValue("current", out value))
            {
                return null;
            }
            current = value as Dictionary<string, object>;
            if (current == null
                || !current.TryGetValue("weather_code", out code) || !(code is int)
                || !current.TryGetValue("temperature_2m", out temperature) || !(temperature is int || temperature is decimal))
            {
                return null;
            }
            report = new WeatherReport { Weather = WeatherOf((int)code), Temperature = (int)Math.Round(Convert.ToDecimal(temperature, CultureInfo.InvariantCulture)) };
            if (answer.TryGetValue("daily", out value))
            {
                report.ReadSun(value as Dictionary<string, object>);
            }
            return report;
        }

        // Takes sunrise and sunset; without them the usual times stay
        // Input: "daily" part of the answer, or null
        // Output: none
        private void ReadSun(Dictionary<string, object> daily)
        {
            int? rise = ReadTime(daily, "sunrise");
            int? set = ReadTime(daily, "sunset");

            if (rise != null && set != null)
            {
                Sunrise = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(rise.Value).ToLocalTime().TimeOfDay;
                // Both are the same in a polar night.
                DayLength = TimeSpan.FromSeconds(Math.Max(0, Math.Min(24 * 60 * 60, (long)set - (long)rise)));
            }
        }

        // Reads the first time of a list
        // Input: "daily" part of the answer or null, name
        // Output: seconds since 1970, or null
        private static int? ReadTime(Dictionary<string, object> daily, string name)
        {
            object value;
            object[] times = daily != null && daily.TryGetValue(name, out value) ? value as object[] : null;

            return times != null && times.Length > 0 ? times[0] as int? : null;
        }

        // Sorts the weather codes of the World Meteorological Organization
        // Input: code
        // Output: weather
        public static Weather WeatherOf(int code)
        {
            if (code >= 95)
            {
                return Weather.Storm;
            }
            if ((code >= 71 && code <= 77) || code == 85 || code == 86)
            {
                return Weather.Snow;
            }
            if (code >= 51)
            {
                return Weather.Rain;
            }
            if (code >= 45)
            {
                return Weather.Fog;
            }
            return code >= 2 ? Weather.Cloudy : Weather.Clear;
        }
    }

    // What the sky above the mascots shows at one moment.
    internal class Sky
    {
        private static readonly TimeSpan OneDay = TimeSpan.FromDays(1);
        public const string BySeason = "By season";
        public const string Auto = "Auto";
        public const string Off = "Off";
        private const double DuskMinutes = 45;
        // Every two hours of a usual day, from the rise to the set
        private static readonly Color[] SunColors = { Color.FromArgb(255, 104, 84), Color.FromArgb(255, 168, 64), Color.FromArgb(255, 206, 60), Color.FromArgb(255, 236, 120), Color.FromArgb(255, 214, 64), Color.FromArgb(255, 170, 44), Color.FromArgb(236, 72, 40) };
        private static readonly Color[] MoonColors = { Color.FromArgb(255, 176, 96), Color.FromArgb(255, 214, 140), Color.FromArgb(255, 240, 196), Color.FromArgb(240, 246, 255), Color.FromArgb(226, 236, 255), Color.FromArgb(206, 220, 248), Color.FromArgb(186, 204, 238) };
        private const int Cold = 18;

        public DateTime Time;
        public Weather Weather;
        public Season Season;
        public Holiday Holiday;

        // Time of day when the sun rises, and how long it stays; real when the weather is
        public TimeSpan Sunrise = TimeSpan.FromHours(6);
        public TimeSpan DayLength = TimeSpan.FromHours(12);

        // Time since the last sunrise, less than a day
        private TimeSpan SinceSunrise
        {
            get { return TimeSpan.FromTicks((Time.TimeOfDay - Sunrise + OneDay).Ticks % OneDay.Ticks); }
        }

        // Tells whether the sun is up
        public bool IsDay
        {
            get { return SinceSunrise < DayLength; }
        }

        // Real temperature, null when the weather is not real
        public int? Temperature;

        // Tells whether ice drifts in the wind of winter
        public bool IsIcy
        {
            get { return Season == Season.Winter && (Temperature == null || Temperature <= Cold); }
        }

        // Tells whether birds fly
        public bool HasBirds
        {
            get { return Season == Season.Summer && IsDay && Weather <= Weather.Cloudy; }
        }

        // Tells whether fireflies glow
        public bool HasFireflies
        {
            get { return Season == Season.Summer && !IsDay && Weather <= Weather.Cloudy; }
        }

        // How red the low sun is, 0 to 1
        public float Dusk
        {
            get
            {
                double fromHorizon = Math.Min(SinceSunrise.TotalMinutes, (DayLength - SinceSunrise).TotalMinutes);

                return IsDay ? (float)Math.Max(0, 1 - fromHorizon / DuskMinutes) : 0;
            }
        }

        // What suits this weather
        public Gear Gear
        {
            get
            {
                Gear gear = IsRainy ? Gear.Umbrella : Gear.None;

                if (Weather == Weather.Snow || Temperature <= Cold || IsIcy)
                {
                    gear |= Gear.Scarf;
                }
                // Shades hide the eyes, so mild days without real news go without.
                if (Weather == Weather.Clear && IsDay && (Temperature != null || Season == Season.Summer))
                {
                    gear |= Gear.Shades;
                }
                return gear;
            }
        }

        // Tells whether dark clouds hang in the sky
        public bool IsRainy
        {
            get { return Weather == Weather.Rain || Weather == Weather.Storm; }
        }

        // Way of the sun or the moon over the sky, 0 to 1
        public float Progress
        {
            get
            {
                TimeSpan sinceSunset = SinceSunrise - DayLength;

                return (float)(IsDay ? SinceSunrise.TotalHours / DayLength.TotalHours : sinceSunset.TotalHours / (OneDay - DayLength).TotalHours);
            }
        }

        // Place of the sun or the moon on its arc: from left to right, and from the horizon
        // up, both 0 to 1
        public PointF Place
        {
            get { return new PointF((float)(1 - Math.Cos(Progress * Math.PI)) / 2, (float)Math.Sin(Progress * Math.PI)); }
        }

        // Color of the sun or the moon
        public Color Light
        {
            get
            {
                Color[] colors = IsDay ? SunColors : MoonColors;
                float place = Progress * (colors.Length - 1);
                int from = Math.Min((int)place, colors.Length - 2);

                return Mix(colors[from], colors[from + 1], place - from);
            }
        }

        // Mixes two colors
        // Input: colors, part of the second one, 0 to 1
        // Output: color
        private static Color Mix(Color first, Color second, float part)
        {
            return Color.FromArgb((int)(first.R + (second.R - first.R) * part), (int)(first.G + (second.G - first.G) * part), (int)(first.B + (second.B - first.B) * part));
        }

        // Tells whether an option needs no weather service
        // Input: value of the weather setting
        // Output: boolean
        public static bool IsFixed(string option)
        {
            return option == BySeason || option == Off || option == "Rain" || option == "Snow";
        }

        // Describes the sky for a moment
        // Input: local time, value of the weather setting, report or null
        // Output: sky
        public static Sky At(DateTime time, string option, WeatherReport report)
        {
            Sky sky = new Sky { Time = time, Season = (Season)(time.Month % 12 / 3), Holiday = HolidayOn(time) };

            if (option == "Snow")
            {
                sky.Weather = Weather.Snow;
            }
            else if (option == "Rain")
            {
                sky.Weather = Weather.Rain;
            }
            else if (!IsFixed(option) && report != null)
            {
                sky.Weather = report.Weather;
                sky.Temperature = report.Temperature;
                sky.Sunrise = report.Sunrise ?? sky.Sunrise;
                sky.DayLength = report.DayLength ?? sky.DayLength;
            }
            return sky;
        }

        // Finds the holiday of a day
        // Input: local date
        // Output: holiday
        public static Holiday HolidayOn(DateTime day)
        {
            // shortcut: this is the Chinese lunar calendar until 2100; the Vietnamese one
            // differs by a day or a month in a few years, such as 2030.
            ChineseLunisolarCalendar moon = new ChineseLunisolarCalendar();
            int moonDay = moon.GetDayOfMonth(day);
            int moonMonth = moon.GetMonth(day);
            int leapMonth = moon.GetLeapMonth(moon.GetYear(day));
            int date = day.Month * 100 + day.Day;

            if (leapMonth > 0 && moonMonth >= leapMonth)
            {
                moonMonth--;
            }
            if ((moonMonth == 12 && moonDay >= 25) || (moonMonth == 1 && moonDay <= 5))
            {
                return Holiday.Tet;
            }
            if (moonMonth == 8 && (moonDay == 14 || moonDay == 15))
            {
                return Holiday.MidAutumn;
            }
            if (date >= 1220 && date <= 1226)
            {
                return Holiday.Christmas;
            }
            switch (date)
            {
                case 1231:
                case 101:
                    return Holiday.NewYear;
                case 214:
                    return Holiday.Valentine;
                case 430:
                case 902:
                    return Holiday.National;
                case 1030:
                case 1031:
                    return Holiday.Halloween;
                default:
                    return Holiday.None;
            }
        }
    }
}
