using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace ClaudeMascot
{
    // Finds and shows the window that a Claude session runs in: the desktop app,
    // an editor or a terminal.
    internal static class AppWindow
    {
        private const int MostSteps = 12;

        // Finds the closest program above this one that has a window
        // Input: none
        // Output: process id, 0 when there is none
        public static int FindOwner()
        {
            Dictionary<int, Native.ProcessEntry> all = ListProcesses();
            HashSet<int> withWindow = new HashSet<int>();
            Native.ProcessEntry entry;
            int id = Process.GetCurrentProcess().Id;

            foreach (KeyValuePair<IntPtr, int> window in ListWindows())
            {
                withWindow.Add(window.Value);
            }
            for (int i = 0; i < MostSteps && all.TryGetValue(id, out entry); i++)
            {
                // Explorer starts everything, so it is never the answer.
                if (string.Equals(entry.File, "explorer.exe", StringComparison.OrdinalIgnoreCase))
                {
                    return 0;
                }
                if (i > 0 && withWindow.Contains(id))
                {
                    return id;
                }
                id = entry.Parent;
            }
            return 0;
        }

        // Tells whether a program still runs, and not another one with its old number
        // Input: process id or 0 when unknown, time when it was running (UTC)
        // Output: boolean
        public static bool IsRunning(int process, DateTime since)
        {
            if (process == Sessions.CloudApp)
            {
                return true;
            }
            try
            {
                if (process == 0)
                {
                    return since > DateTime.UtcNow.AddSeconds(-(double)Stopwatch.GetTimestamp() / Stopwatch.Frequency);
                }
                using (Process program = Process.GetProcessById(process))
                {
                    return program.StartTime.ToUniversalTime() <= since;
                }
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
            catch (Win32Exception)
            {
                // It runs with more rights than the mascot.
                return true;
            }
        }

        // Shows a session: first its window, then the session inside it
        // Input: status of the session
        // Output: false when there is nothing to show
        public static bool Open(Status status)
        {
            bool isRight;
            bool isShown = Show(status.App, status.Folder, out isRight);

            // An editor opens the link in the window in front, so in a wrong window
            // it would start a second copy of the session.
            if (status.Link == "" || (status.Link.StartsWith(SessionLink.EditorLink, StringComparison.Ordinal) && !isRight))
            {
                return isShown;
            }
            return Start(status.Link) || isShown;
        }

        // Opens Claude in the app used last, or starts an app that has it
        // Input: none
        // Output: false when there is no such app
        public static bool OpenClaude()
        {
            Dictionary<int, Native.ProcessEntry> all = ListProcesses();
            List<int> open = ListWindows().Select(window => window.Value).Where(all.ContainsKey).ToList();
            ClaudeApp app = ClaudeApp.Choose(open.Select(id => all[id].File), item => item.IsInstalled());
            bool isRight;
            bool isShown;

            if (app == null)
            {
                return false;
            }
            isShown = Show(open.Find(id => app.IsFile(all[id].File)), "", out isRight);
            // The window of the desktop app is Claude already; a link would leave the open chat.
            return (isShown && !app.IsEditor) || Start(app.Link) || isShown;
        }

        // Shows the folder of a session. Any program can send events to the mascot, so
        // only a folder that exists is opened, and never a file.
        // Input: path
        // Output: none
        public static void OpenFolder(string path)
        {
            if (Directory.Exists(path))
            {
                // Explorer does not understand a slash in a path.
                using (Process.Start("explorer.exe", "\"" + Path.GetFullPath(path) + "\""))
                {
                }
            }
        }

        // Opens a link in its app
        // Input: link
        // Output: false when Windows cannot open it
        private static bool Start(string link)
        {
            try
            {
                using (Process.Start(link))
                {
                    return true;
                }
            }
            catch (Win32Exception error)
            {
                Log.Write(error.ToString());
                return false;
            }
        }

        // Brings the window of a session to the front
        // Input: process id, folder of the session
        // Output: false when there is no window, and whether it is surely the right one
        private static bool Show(int process, string folder, out bool isRight)
        {
            // The list starts with the window used last. An editor can have one
            // window per folder, and then its title tells them apart.
            List<IntPtr> windows = ListWindows().Where(window => window.Value == process).Select(window => window.Key).ToList();
            List<IntPtr> named = windows.Where(window => folder != "" && TitleOf(window).IndexOf(folder, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            IntPtr best = named.Concat(windows).FirstOrDefault();

            isRight = named.Count == 1 || windows.Count == 1;
            if (best == IntPtr.Zero)
            {
                return false;
            }
            if (Native.IsIconic(best))
            {
                Native.ShowWindow(best, Native.SW_RESTORE);
            }
            isRight &= Native.SetForegroundWindow(best);
            return true;
        }

        // Lists the visible windows with a title, front to back
        // Input: none
        // Output: windows with their process ids
        private static List<KeyValuePair<IntPtr, int>> ListWindows()
        {
            List<KeyValuePair<IntPtr, int>> windows = new List<KeyValuePair<IntPtr, int>>();

            Native.EnumWindows(delegate(IntPtr window, IntPtr data)
            {
                int process;

                if (Native.IsWindowVisible(window) && TitleOf(window) != "")
                {
                    Native.GetWindowThreadProcessId(window, out process);
                    windows.Add(new KeyValuePair<IntPtr, int>(window, process));
                }
                return true;
            }, IntPtr.Zero);
            return windows;
        }

        // Reads the title of a window
        // Input: window
        // Output: title
        private static string TitleOf(IntPtr window)
        {
            StringBuilder title = new StringBuilder(512);

            Native.GetWindowText(window, title, title.Capacity);
            return title.ToString();
        }

        // Lists all running programs
        // Input: none
        // Output: programs by process id
        private static Dictionary<int, Native.ProcessEntry> ListProcesses()
        {
            Dictionary<int, Native.ProcessEntry> all = new Dictionary<int, Native.ProcessEntry>();
            Native.ProcessEntry entry = new Native.ProcessEntry { Size = Marshal.SizeOf(typeof(Native.ProcessEntry)) };
            IntPtr snapshot = Native.CreateToolhelp32Snapshot(Native.TH32CS_SNAPPROCESS, 0);

            for (bool found = Native.Process32First(snapshot, ref entry); found; found = Native.Process32Next(snapshot, ref entry))
            {
                all[entry.Id] = entry;
            }
            Native.CloseHandle(snapshot);
            return all;
        }
    }
}
