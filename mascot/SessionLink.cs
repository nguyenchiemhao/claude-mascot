using System.Text.RegularExpressions;

namespace ClaudeMascot
{
    // Links that open one session in the app where it runs.
    internal static class SessionLink
    {
        public const string EditorLink = "vscode://anthropic.claude-code/open?session=";
        public const string Cloud = "cloud";
        private const string VisualStudioCode = "claude-vscode";
        private const string CloudPrefix = "cse_";

        // Builds the link of a session. Any program can send events to the mascot,
        // so only plain ids get into a link.
        // Input: kind of app, id of the session in the desktop app, session id
        // Output: link, empty when the app has none, such as a terminal
        public static string For(string host, string hostSession, string session)
        {
            // shortcut: the app uses this link itself but does not document it; if it
            // stops working, a click still shows the window.
            if (host == "claude-desktop" && Regex.IsMatch(hostSession, @"\Alocal_[A-Za-z0-9-]{1,64}\z"))
            {
                return "claude://code/continue?session=" + hostSession;
            }
            if (host == VisualStudioCode && Regex.IsMatch(session, @"\A[A-Za-z0-9-]{1,64}\z"))
            {
                return EditorLink + session;
            }
            if (host == Cloud && IsCloudSession(session))
            {
                return "https://claude.ai/code/session_" + session.Substring(CloudPrefix.Length);
            }
            return "";
        }

        // Tells whether an id is one of a cloud session
        // Input: session id
        // Output: boolean
        public static bool IsCloudSession(string session)
        {
            return Regex.IsMatch(session, @"\A" + CloudPrefix + @"[A-Za-z0-9]{1,64}\z");
        }
    }
}
