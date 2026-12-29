using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ClaudeMascot
{
    // Finds and shows the window that a Claude session runs in: the desktop app,
    // an editor or a terminal.
    internal static class AppWindow
    {
        private const int MostSteps = 12;
        private const int LongestHandoverMs = 10000;
        private const int FocusMs = 300;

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
            bool isShown;

            if (SessionLink.IsCloudLink(status.Link))
            {
                // Browsers can take a moment to answer.
                Task.Run(() => OpenPage(status.Link));
                return true;
            }
            if (HasTwin(status) && AskEditor(status))
            {
                return true;
            }
            isShown = Show(status.App, status.Folder, out isRight);
            // An editor opens the link in the window in front, so in a wrong window
            // it would start a second copy of the session.
            if (status.Link == "" || (status.Link.StartsWith(SessionLink.EditorLink, StringComparison.Ordinal) && !isRight))
            {
                return isShown;
            }
            return Start(status.Link) || isShown;
        }

        // Shows a page in the browser tab that has it, or in a new one
        // Input: link
        // Output: none
        private static void OpenPage(string link)
        {
            Dictionary<int, Native.ProcessEntry> all = ListProcesses();
            List<IntPtr> browsers = ListWindows().Where(window => all.ContainsKey(window.Value) && BrowserTab.IsBrowser(all[window.Value].File)).Select(window => window.Key).ToList();
            IntPtr found = BrowserTab.Select(browsers, link);

            if (found == IntPtr.Zero)
            {
                Start(link);
                return;
            }
            Raise(found);
        }

        // Tells whether several windows of the program have the folder name of a session
        // in their title, such as two clones of one project
        // Input: status of the session
        // Output: boolean
        private static bool HasTwin(Status status)
        {
            return status.Folder != "" && ListWindows().Count(window => window.Value == status.App && IsNamed(window.Key, status.Folder)) > 1;
        }

        // Starts the editor of a session with its folder: the editor then shows the
        // window that has this folder open. The session follows in the background.
        // Input: status of the session
        // Output: false when the program is no known editor or the folder is gone
        private static bool AskEditor(Status status)
        {
            ProcessStartInfo start;
            Process handover;

            try
            {
                using (Process editor = Process.GetProcessById(status.App))
                {
                    start = new ProcessStartInfo(editor.MainModule.FileName) { UseShellExecute = false };
                }
                if (!Directory.Exists(status.Path) || !ClaudeApp.All.Any(app => app.IsEditor && app.IsFile(Path.GetFileName(start.FileName))))
                {
                    return false;
                }
                start.Arguments = "\"" + Path.GetFullPath(status.Path).TrimEnd('\\') + "\"";
                // Set in the terminal of an editor, it would start Node instead.
                start.EnvironmentVariables.Remove("ELECTRON_RUN_AS_NODE");
                handover = Process.Start(start);
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
            catch (Win32Exception error)
            {
                Log.Write(error.ToString());
                return false;
            }
            Task.Run(() => FinishHandover(handover, status));
            return true;
        }

        // Opens the session once the editor has brought its window to the front
        // Input: started editor, which ends when the running one has taken over; status
        // Output: none
        private static void FinishHandover(Process handover, Status status)
        {
            int front;

            using (handover)
            {
                if (status.Link == "" || !handover.WaitForExit(LongestHandoverMs))
                {
                    return;
                }
            }
            Thread.Sleep(FocusMs);
            Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out front);
            if (front == status.App)
            {
                Start(status.Link);
            }
        }

        // Tells whether the user has the window of a session in front. Windows with the
        // same folder name cannot be told apart here.
        // Input: status of the session
        // Output: boolean
        public static bool IsInFront(Status status)
        {
            IntPtr window = Native.GetForegroundWindow();
            int process;

            Native.GetWindowThreadProcessId(window, out process);
            return process != 0 && process == status.App && (IsNamed(window, status.Folder) || ListWindows().Count(other => other.Value == process) == 1);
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
            List<IntPtr> named = windows.Where(window => folder != "" && IsNamed(window, folder)).ToList();
            IntPtr best = named.Concat(windows).FirstOrDefault();

            isRight = named.Count == 1 || windows.Count == 1;
            if (best == IntPtr.Zero)
            {
                return false;
            }
            isRight &= Raise(best);
            return true;
        }

        // Brings a window to the front
        // Input: window
        // Output: false when Windows does not allow it
        private static bool Raise(IntPtr window)
        {
            if (Native.IsIconic(window))
            {
                Native.ShowWindow(window, Native.SW_RESTORE);
            }
            return Native.SetForegroundWindow(window);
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

        // Tells whether the title of a window has the name of a folder
        // Input: window, folder
        // Output: boolean
        private static bool IsNamed(IntPtr window, string folder)
        {
            return TitleOf(window).IndexOf(folder, StringComparison.OrdinalIgnoreCase) >= 0;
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
