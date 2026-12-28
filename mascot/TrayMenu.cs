using System;
using System.Windows.Forms;

namespace ClaudeMascot
{
    // Menu of the tray icon: the summary of the day, the settings and the switches.
    internal static class TrayMenu
    {
        // Builds the menu
        // Input: settings, function that describes the day, and what to do after a
        // setting has changed, to go back to the corner and to restart
        // Output: menu
        public static ContextMenuStrip Create(Settings settings, Func<string> describeDay, Action<Setting> onChange, Action goToCorner, Action restart)
        {
            ToolStripMenuItem today = new ToolStripMenuItem { Enabled = false };
            ToolStripMenuItem autoStart = new ToolStripMenuItem("Start with Windows");
            ContextMenuStrip menu = new ContextMenuStrip();

            autoStart.Click += delegate { AutoStart.SetEnabled(!AutoStart.IsEnabled()); };
            menu.Opening += delegate
            {
                today.Text = describeDay();
                autoStart.Checked = AutoStart.IsEnabled();
            };
            menu.Items.Add(today);
            menu.Items.Add(new ToolStripSeparator());
            foreach (Setting setting in settings.All)
            {
                menu.Items.Add(CreateChoice(setting, onChange));
            }
            menu.Items.Add("Back to the corner", null, delegate { goToCorner(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(autoStart);
            menu.Items.Add("Restart", null, delegate { restart(); });
            menu.Items.Add("Exit", null, delegate { Application.Exit(); });
            return menu;
        }

        // Builds the submenu of one setting, with a mark at the current value
        // Input: setting, what to do after a change
        // Output: menu item
        private static ToolStripMenuItem CreateChoice(Setting setting, Action<Setting> onChange)
        {
            ToolStripMenuItem choice = new ToolStripMenuItem(setting.Name);

            foreach (string option in setting.Options)
            {
                string value = option;

                choice.DropDownItems.Add(value, null, delegate
                {
                    setting.Value = value;
                    onChange(setting);
                });
            }
            choice.DropDownOpening += delegate
            {
                foreach (ToolStripMenuItem item in choice.DropDownItems)
                {
                    item.Checked = item.Text == setting.Value;
                }
            };
            return choice;
        }
    }
}
