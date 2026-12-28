using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace ClaudeMascot
{
    // The apps that Claude can be opened in: the desktop app, and VS Code with the
    // editors built from it when they have the Claude Code extension.
    internal sealed class ClaudeApp
    {
        // In the order in which they are started when none is open.
        public static readonly ClaudeApp[] All =
        {
            new ClaudeApp("Claude.exe", "claude", ""),
            new ClaudeApp("Code.exe", "vscode", ".vscode"),
            new ClaudeApp("Code - Insiders.exe", "vscode-insiders", ".vscode-insiders"),
            new ClaudeApp("Cursor.exe", "cursor", ".cursor"),
            new ClaudeApp("Windsurf.exe", "windsurf", ".windsurf"),
            new ClaudeApp("VSCodium.exe", "vscodium", ".vscode-oss"),
        };

        public readonly string File;
        private readonly string scheme;
        private readonly string folder;

        // Describes an app
        // Input: program file, start of its links, its folder in the user's home or
        // empty for the desktop app
        private ClaudeApp(string file, string scheme, string folder)
        {
            File = file;
            this.scheme = scheme;
            this.folder = folder;
        }

        public bool IsEditor
        {
            get { return folder != ""; }
        }

        // Opens Claude in this app, which starts when it does not run
        public string Link
        {
            get { return scheme + (IsEditor ? "://anthropic.claude-code/open" : "://claude.ai/new"); }
        }

        // Chooses the app to open: the one used last, else one that can be started
        // Input: program files of the open windows, front to back, and a test for
        // apps that are installed
        // Output: app, null when there is none
        public static ClaudeApp Choose(IEnumerable<string> open, Func<ClaudeApp, bool> isInstalled)
        {
            List<ClaudeApp> installed = All.Where(isInstalled).ToList();

            return open.Select(file => installed.Find(app => app.IsFile(file))).FirstOrDefault(app => app != null) ?? installed.FirstOrDefault();
        }

        // Tells whether a program file is the one of this app
        // Input: file name
        // Output: boolean
        public bool IsFile(string file)
        {
            return string.Equals(File, file, StringComparison.OrdinalIgnoreCase);
        }

        // Tells whether this app is installed, for an editor with the extension
        // Input: none
        // Output: boolean
        public bool IsInstalled()
        {
            string extensions = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), folder, "extensions");

            using (RegistryKey command = Registry.ClassesRoot.OpenSubKey(scheme + @"\shell\open\command"))
            {
                return command != null && (!IsEditor || (Directory.Exists(extensions) && Directory.EnumerateDirectories(extensions, "anthropic.claude-code-*").Any()));
            }
        }
    }
}
