using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace ClaudeMascot
{
    // Runs inside a Claude Code hook: passes the event to the mascot and ends.
    // It never prints and never fails, so Claude works the same without a mascot.
    internal static class HookSender
    {
        private const uint TimeoutMs = 1000;

        // Reads the hook input and sends it to the running mascot
        // Input: none, the JSON is on standard input
        // Output: none
        public static void Run()
        {
            IntPtr mascot = Native.FindWindow(null, MascotWindow.WindowTitle);
            HookEvent hook;
            string project = ReadVariable("CLAUDE_PROJECT_DIR");

            if (mascot == IntPtr.Zero)
            {
                return;
            }
            try
            {
                using (StreamReader input = new StreamReader(Console.OpenStandardInput(), Encoding.UTF8))
                {
                    hook = HookEvent.FromJson(input.ReadToEnd(), Process.GetCurrentProcess().StartTime.ToUniversalTime().Ticks);
                }
                if (hook != null)
                {
                    hook.App = AppWindow.FindOwner();
                    hook.Host = ReadVariable("CLAUDE_CODE_ENTRYPOINT");
                    hook.HostSession = ReadVariable("CLAUDE_CODE_HOST_SESSION_ID");
                    hook.Org = ReadOrg(hook.Host);
                    hook.Account = Usage.NameOf(ReadVariable("CLAUDE_CODE_USER_EMAIL"));
                    // The log of an agent is another file, and its memory is not shown.
                    if (hook.Agent == "" && (hook.Name == "PostToolUse" || hook.Name == "Stop" || hook.Name == "UserPromptSubmit"))
                    {
                        hook.Context = ContextReader.Read(hook.LogFile);
                    }
                    // The current folder changes with every cd, the project does not.
                    if (project != "")
                    {
                        hook.Folder = HookEvent.LastPart(project);
                        hook.Path = project;
                    }
                    Send(mascot, hook.ToText());
                }
            }
            catch (Exception error)
            {
                Log.Write(error.ToString());
            }
        }

        // Finds the organization that pays for the session
        // Input: kind of app that runs it
        // Output: id, empty for the one that Claude Code is signed in to, "?" when unknown
        private static string ReadOrg(string host)
        {
            string org = ReadVariable("CLAUDE_CODE_ORGANIZATION_UUID");

            // The desktop app and other configuration folders have a sign-in of their own.
            return org == "" && (host == "claude-desktop" || ReadVariable("CLAUDE_CONFIG_DIR") != "") ? "?" : org;
        }

        // Reads what Claude Code tells its hooks beside the JSON
        // Input: name of the environment variable
        // Output: value without tabs, empty when missing
        private static string ReadVariable(string name)
        {
            return (Environment.GetEnvironmentVariable(name) ?? "").Replace('\t', ' ');
        }

        // Sends text to another process
        // Input: window, text
        // Output: none
        private static void Send(IntPtr window, string text)
        {
            IntPtr result;
            Native.CopyData data = new Native.CopyData { Size = text.Length * sizeof(char), Data = Marshal.StringToHGlobalUni(text) };
            IntPtr message = Marshal.AllocHGlobal(Marshal.SizeOf(data));

            try
            {
                Marshal.StructureToPtr(data, message, false);
                Native.SendMessageTimeout(window, Native.WM_COPYDATA, IntPtr.Zero, message, Native.SMTO_NORMAL, TimeoutMs, out result);
            }
            finally
            {
                Marshal.FreeHGlobal(message);
                Marshal.FreeHGlobal(data.Data);
            }
        }
    }
}
