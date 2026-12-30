using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

namespace ClaudeMascot
{
    // Finds the usage of the accounts in the files that Claude Code and the Claude desktop
    // app keep on this PC. It never touches a sign-in.
    internal class UsageWatcher
    {
        private const int AskTimeoutMs = 60000;
        private static readonly TimeSpan LookPause = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan AskPause = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan AskPauseAtLimit = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan KeepTime = TimeSpan.FromHours(5);
        private static readonly string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        private static readonly string LoginFile = Path.Combine(Home, ".claude.json");
        private readonly object gate = new object();
        private List<Usage> found = new List<Usage>();
        // Numbers of the account of Claude Code since the start of the mascot
        private List<Usage> loginSamples = new List<Usage>();
        private string login = "";
        private DateTime loginReadAt;
        private DateTime lookedAt;
        private DateTime askedAt;

        // Organization that Claude Code is signed in to, empty when unknown
        public string Login
        {
            get
            {
                lock (gate)
                {
                    return login;
                }
            }
        }

        // Gets the usages, and looks for news when it is time
        // Input: current time, when the account of Claude Code was used, and when a limit
        // stopped it
        // Output: usages
        public List<Usage> Current(DateTime now, DateTime usedAt, DateTime stoppedAt)
        {
            bool isStopped;

            lock (gate)
            {
                if (now - lookedAt >= LookPause)
                {
                    lookedAt = now;
                    // Nobody has used the account since the last news: then nothing has changed.
                    isStopped = stoppedAt > loginReadAt && now - askedAt >= AskPauseAtLimit;
                    if (isStopped || (usedAt > loginReadAt && now - loginReadAt >= AskPause && now - askedAt >= AskPause))
                    {
                        askedAt = now;
                        ThreadPool.QueueUserWorkItem(delegate { Ask(); Look(); });
                    }
                    else
                    {
                        ThreadPool.QueueUserWorkItem(delegate { Look(); });
                    }
                }
                return Usage.Merge(found, now);
            }
        }

        // Reads the files
        // Input: none
        // Output: none
        private void Look()
        {
            List<Usage> all = new List<Usage>();
            Usage own;

            try
            {
                own = File.Exists(LoginFile) ? Usage.FromLogin(ReadText(LoginFile)) : null;
                foreach (string file in FindHistories())
                {
                    all.AddRange(Usage.FromDesktop(ReadText(file)));
                }
            }
            catch (IOException)
            {
                // Somebody writes it just now; the next look comes soon.
                return;
            }
            catch (UnauthorizedAccessException)
            {
                return;
            }
            lock (gate)
            {
                if (own != null)
                {
                    loginSamples.RemoveAll(sample => sample.Org != own.Org || sample.ReadAt >= own.ReadAt || own.ReadAt - sample.ReadAt > KeepTime);
                    loginSamples.Add(own);
                    all.Add(Usage.WithForecast(loginSamples));
                    login = own.Org;
                    loginReadAt = own.ReadAt;
                }
                found = all;
            }
        }

        // Finds the histories of the desktop app, whose folder has changed its place before
        // Input: none
        // Output: paths
        private static IEnumerable<string> FindHistories()
        {
            string data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Claude-Data");
            string old = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Claude");

            return (Directory.Exists(data) ? Directory.GetDirectories(data) : new string[0])
                .Concat(new[] { old })
                .Select(folder => Path.Combine(folder, "plan-usage-history.json"))
                .Where(File.Exists);
        }

        // Reads a file that another program may be writing
        // Input: path
        // Output: text
        private static string ReadText(string path)
        {
            using (FileStream file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (StreamReader reader = new StreamReader(file))
            {
                return reader.ReadToEnd();
            }
        }

        // Lets Claude Code itself renew its numbers with its command /usage, which starts no
        // turn and costs nothing
        // Input: none
        // Output: none
        private static void Ask()
        {
            string program = FindClaude();

            if (program == "")
            {
                return;
            }
            try
            {
                using (Process claude = new Process())
                {
                    claude.StartInfo = new ProcessStartInfo(program, "-p /usage --no-session-persistence --settings \"{\\\"disableAllHooks\\\":true}\"")
                    {
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardInput = true,
                        RedirectStandardOutput = true,
                        WorkingDirectory = Path.GetTempPath(),
                    };
                    claude.OutputDataReceived += delegate { };
                    claude.Start();
                    claude.StandardInput.Close();
                    claude.BeginOutputReadLine();
                    if (!claude.WaitForExit(AskTimeoutMs))
                    {
                        claude.Kill();
                        Log.Write("Usage: Claude Code did not answer.");
                    }
                }
            }
            catch (System.ComponentModel.Win32Exception error)
            {
                Log.Write("Usage: " + error.Message);
            }
            catch (InvalidOperationException)
            {
                // It ended just before it was stopped.
            }
        }

        // Finds the program of Claude Code: the installed one, or the one inside VS Code
        // Input: none
        // Output: path, empty when there is none
        private static string FindClaude()
        {
            string installed = Path.Combine(Home, @".local\bin\claude.exe");
            string extensions = Path.Combine(Home, @".vscode\extensions");

            if (File.Exists(installed))
            {
                return installed;
            }
            return (Directory.Exists(extensions) ? Directory.GetDirectories(extensions, "anthropic.claude-code-*") : new string[0])
                .Select(folder => Path.Combine(folder, @"resources\native-binary\claude.exe"))
                .Where(File.Exists)
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .FirstOrDefault() ?? "";
        }
    }
}
