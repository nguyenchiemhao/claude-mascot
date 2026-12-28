using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ClaudeMascot
{
    // Starts the app when the user signs in to Windows.
    internal static class AutoStart
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private static readonly string AppName = Assembly.GetExecutingAssembly().GetName().Name;

        // Tells whether the app starts with Windows
        // Input: none
        // Output: boolean
        public static bool IsEnabled()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey))
            {
                return key != null && key.GetValue(AppName) != null;
            }
        }

        // Turns starting with Windows on or off
        // Input: enabled
        // Output: none
        public static void SetEnabled(bool enabled)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (enabled)
                {
                    key.SetValue(AppName, "\"" + Application.ExecutablePath + "\"");
                }
                else
                {
                    key.DeleteValue(AppName, false);
                }
            }
        }
    }
}
