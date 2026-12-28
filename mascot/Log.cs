using System;
using System.IO;
using System.Reflection;

namespace ClaudeMascot
{
    // Writes problems to a text file in the user's local app data folder.
    internal static class Log
    {
        public static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Assembly.GetExecutingAssembly().GetName().Name);

        // Adds one line to the log
        // Input: message
        // Output: none
        public static void Write(string message)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                File.AppendAllText(Path.Combine(Folder, "log.txt"), DateTime.Now.ToString("s") + " " + message + Environment.NewLine);
            }
            catch (IOException)
            {
                // The log is the last resort, so there is nowhere left to report this.
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
