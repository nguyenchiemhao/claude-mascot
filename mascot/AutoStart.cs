using System;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ClaudeMascot
{
    // Tray menu with the summary of the day and the switches.
    internal static class AutoStart
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private static readonly string AppName = Assembly.GetExecutingAssembly().GetName().Name;

        // Builds the menu of the tray icon
        // Input: function that describes the day
        // Output: menu
        public static ContextMenuStrip CreateMenu(Func<string> describeDay)
        {
            ToolStripMenuItem today = new ToolStripMenuItem { Enabled = false };
            ToolStripMenuItem sound = new ToolStripMenuItem("Sound when Claude needs you");
            ToolStripMenuItem autoStart = new ToolStripMenuItem("Start with Windows");
            ContextMenuStrip menu = new ContextMenuStrip();

            autoStart.Click += delegate { SetEnabled(!IsEnabled()); };
            sound.Click += delegate { Chime.SetEnabled(!Chime.IsEnabled()); };
            menu.Opening += delegate
            {
                today.Text = describeDay();
                sound.Checked = Chime.IsEnabled();
                autoStart.Checked = IsEnabled();
            };
            menu.Items.Add(today);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(sound);
            menu.Items.Add(autoStart);
            menu.Items.Add("Exit", null, delegate { Application.Exit(); });
            return menu;
        }

        // Tells whether the app starts with Windows
        // Input: none
        // Output: boolean
        private static bool IsEnabled()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey))
            {
                return key != null && key.GetValue(AppName) != null;
            }
        }

        // Turns starting with Windows on or off
        // Input: enabled
        // Output: none
        private static void SetEnabled(bool enabled)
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
