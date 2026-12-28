using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Threading;

namespace ClaudeMascot
{
    // Listens to the private channel at ntfy.sh for news of cloud sessions.
    internal sealed class CloudListener : IDisposable
    {
        private const string Server = "https://ntfy.sh/";
        private const int TimeoutMs = 30000;
        // The server sends a sign of life every 45 seconds.
        private const int SilenceMs = 120000;
        private const int PauseMs = 30000;
        private readonly string topic;
        private readonly Action<CloudNews> onNews;
        private readonly ManualResetEvent stopped = new ManualResetEvent(false);
        private readonly object gate = new object();
        private HttpWebRequest request;
        private string lastId;
        private bool hasProblem;

        // Starts to listen in the background, first to what came since the last run
        // Input: name of the channel, last message that was read or empty, what to do
        // with news (on another thread)
        public CloudListener(string topic, string lastId, Action<CloudNews> onNews)
        {
            this.topic = topic;
            this.lastId = lastId;
            this.onNews = onNews;
            new Thread(Listen) { IsBackground = true, Name = "Cloud sessions" }.Start();
        }

        // Makes up the name of a new channel. It works like a password.
        // Input: none
        // Output: name
        public static string CreateTopic()
        {
            byte[] bytes = new byte[16];

            using (RandomNumberGenerator random = RandomNumberGenerator.Create())
            {
                random.GetBytes(bytes);
            }
            return "claude-mascot-" + BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
        }

        // Stops listening
        // Input: none
        // Output: none
        public void Dispose()
        {
            stopped.Set();
            lock (gate)
            {
                if (request != null)
                {
                    request.Abort();
                }
            }
        }

        // Connects again and again until the end
        // Input: none
        // Output: none
        private void Listen()
        {
            do
            {
                try
                {
                    ReadChannel();
                }
                catch (WebException error)
                {
                    Report(error);
                }
                catch (IOException error)
                {
                    Report(error);
                }
                catch (ObjectDisposedException error)
                {
                    Report(error);
                }
            }
            while (!stopped.WaitOne(PauseMs));
        }

        // Reads the channel until the connection ends
        // Input: none
        // Output: none
        private void ReadChannel()
        {
            string line;
            CloudNews news;

            lock (gate)
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                request = (HttpWebRequest)WebRequest.Create(Server + topic + "/json?since=" + (lastId == "" ? "all" : Uri.EscapeDataString(lastId)));
                request.Timeout = TimeoutMs;
                request.ReadWriteTimeout = SilenceMs;
            }
            if (stopped.WaitOne(0))
            {
                return;
            }
            using (WebResponse response = request.GetResponse())
            using (StreamReader reader = new StreamReader(response.GetResponseStream()))
            {
                hasProblem = false;
                while ((line = reader.ReadLine()) != null && !stopped.WaitOne(0))
                {
                    news = CloudNews.FromJson(line);
                    if (news != null)
                    {
                        lastId = news.Id;
                        onNews(news);
                    }
                }
            }
        }

        // Logs the first of several failures in a row
        // Input: error
        // Output: none
        private void Report(Exception error)
        {
            if (!hasProblem && !stopped.WaitOne(0))
            {
                Log.Write("Cloud sessions: " + error.Message);
            }
            hasProblem = true;
        }
    }
}
