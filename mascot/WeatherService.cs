using System;
using System.Device.Location;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;

namespace ClaudeMascot
{
    // Asks Open-Meteo for the weather of the city that the user has chosen, or of the
    // place that Windows reports in the automatic mode. Otherwise it sends nothing.
    internal class WeatherService
    {
        private const int TimeoutMs = 10000;
        private const int LocationTimeoutMs = 20000;
        private const int LocationStepMs = 250;
        private static readonly TimeSpan Pause = TimeSpan.FromMinutes(30);
        private static readonly TimeSpan PauseAfterError = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan Outdated = TimeSpan.FromHours(3);
        private readonly object gate = new object();
        private string city = "";
        private WeatherReport report;
        private DateTime reportedAt;
        private DateTime nextRequest;
        private string problem = "";

        // Tells why there is no report, empty when nothing has gone wrong
        public string Problem
        {
            get
            {
                lock (gate)
                {
                    return problem;
                }
            }
        }

        // Gets the last report and asks for a new one when it is time
        // Input: value of the weather setting
        // Output: report, or null when there is none for this city
        public WeatherReport Current(string option)
        {
            DateTime now = DateTime.UtcNow;

            lock (gate)
            {
                if (option != city)
                {
                    city = option;
                    report = null;
                    problem = "";
                    nextRequest = now;
                }
                if (!Sky.IsFixed(option) && now >= nextRequest)
                {
                    nextRequest = now + Pause;
                    ThreadPool.QueueUserWorkItem(delegate { Ask(option); });
                }
                return now - reportedAt <= Outdated ? report : null;
            }
        }

        // Asks the service and keeps its answer
        // Input: city, or the automatic mode
        // Output: none
        private void Ask(string asked)
        {
            WeatherReport answer = null;
            string error = "The weather service sent an unknown answer.";
            string url = asked == Sky.Auto ? Locate() : WeatherReport.UrlFor(asked);

            if (url == "")
            {
                error = "No location. Turn on Location in the Windows settings.";
            }
            else
            {
                answer = Request(url, ref error);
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
                    problem = "";
                    return;
                }
                nextRequest = DateTime.UtcNow + PauseAfterError;
                if (problem == "")
                {
                    Log.Write("Weather: " + error);
                }
                problem = error;
            }
        }

        // Sends one request to the weather service
        // Input: address, text that takes the reason of a failure
        // Output: report, or null
        private static WeatherReport Request(string url, ref string error)
        {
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
                    return WeatherReport.FromJson(reader.ReadToEnd());
                }
            }
            catch (WebException failure)
            {
                error = failure.Message;
            }
            catch (IOException failure)
            {
                error = failure.Message;
            }
            return null;
        }

        // Asks Windows where the PC is
        // Input: none
        // Output: address for the weather there, empty when Windows does not tell
        private static string Locate()
        {
            try
            {
                using (GeoCoordinateWatcher watcher = new GeoCoordinateWatcher())
                {
                    watcher.Start(true);
                    for (int waited = 0; waited < LocationTimeoutMs && watcher.Position.Location.IsUnknown && watcher.Permission != GeoPositionPermission.Denied; waited += LocationStepMs)
                    {
                        Thread.Sleep(LocationStepMs);
                    }
                    return watcher.Position.Location.IsUnknown ? "" : WeatherReport.UrlFor(watcher.Position.Location.Latitude, watcher.Position.Location.Longitude);
                }
            }
            catch (COMException failure)
            {
                Log.Write("Location: " + failure.Message);
                return "";
            }
        }
    }
}
