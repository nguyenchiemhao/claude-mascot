using System;
using System.IO;
using System.Net;
using System.Threading;

namespace ClaudeMascot
{
    // Asks Open-Meteo for the weather of the city that the user has chosen. Without
    // a city it sends nothing.
    internal class WeatherService
    {
        private const int TimeoutMs = 10000;
        private static readonly TimeSpan Pause = TimeSpan.FromMinutes(30);
        private static readonly TimeSpan PauseAfterError = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan Outdated = TimeSpan.FromHours(3);
        private readonly object gate = new object();
        private string city = "";
        private WeatherReport report;
        private DateTime reportedAt;
        private DateTime nextRequest;
        private bool hasFailed;

        // Gets the last report and asks for a new one when it is time
        // Input: value of the weather setting
        // Output: report, or null when there is none for this city
        public WeatherReport Current(string option)
        {
            DateTime now = DateTime.UtcNow;
            string url = WeatherReport.UrlFor(option);

            lock (gate)
            {
                if (option != city)
                {
                    city = option;
                    report = null;
                    nextRequest = now;
                }
                if (url != "" && now >= nextRequest)
                {
                    nextRequest = now + Pause;
                    ThreadPool.QueueUserWorkItem(delegate { Ask(option, url); });
                }
                return now - reportedAt <= Outdated ? report : null;
            }
        }

        // Asks the service and keeps its answer
        // Input: city, address
        // Output: none
        private void Ask(string asked, string url)
        {
            WeatherReport answer = null;
            string problem = "The weather service sent an unknown answer.";

            try
            {
                HttpWebRequest request;

                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                request = (HttpWebRequest)WebRequest.Create(url);
                request.Timeout = TimeoutMs;
                request.ReadWriteTimeout = TimeoutMs;
                using (WebResponse response = request.GetResponse())
                using (StreamReader reader = new StreamReader(response.GetResponseStream()))
                {
                    answer = WeatherReport.FromJson(reader.ReadToEnd());
                }
            }
            catch (WebException error)
            {
                problem = error.Message;
            }
            catch (IOException error)
            {
                problem = error.Message;
            }
            lock (gate)
            {
                if (asked != city)
                {
                    return;
                }
                if (answer != null)
                {
                    report = answer;
                    reportedAt = DateTime.UtcNow;
                    hasFailed = false;
                    return;
                }
                nextRequest = DateTime.UtcNow + PauseAfterError;
                if (!hasFailed)
                {
                    hasFailed = true;
                    Log.Write("Weather: " + problem);
                }
            }
        }
    }
}
