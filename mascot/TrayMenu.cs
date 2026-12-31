using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace ClaudeMascot
{
    // Menu of the tray icon: the summary of the day, the settings and the switches.
    internal static class TrayMenu
    {
        private const int MostSessions = 10;

        // Builds the menu
        // Input: window that it controls
        // Output: menu
        public static ContextMenuStrip Create(MascotWindow window)
        {
            ToolStripMenuItem today = new ToolStripMenuItem { Enabled = false };
            ToolStripMenuItem weather = new ToolStripMenuItem { Enabled = false };
            ToolStripMenuItem autoStart = new ToolStripMenuItem("Start with Windows");
            ToolStripMenuItem focus = new ToolStripMenuItem();
            ToolStripMenuItem meeting = new ToolStripMenuItem();
            ToolStripMenuItem cloudScript = new ToolStripMenuItem("Copy cloud setup script");
            ContextMenuStrip menu = new ContextMenuStrip();
            int fixedItems = 0;

            autoStart.Click += delegate { AutoStart.SetEnabled(!AutoStart.IsEnabled()); };
            cloudScript.Click += delegate { window.CopyCloudScript(); };
            menu.Opening += delegate
            {
                cloudScript.Visible = window.Settings.IsCloudOn;
                today.Text = window.DescribeDay();
                weather.Text = window.DescribeWeather();
                weather.Visible = weather.Text != "";
                while (menu.Items.Count > fixedItems)
                {
                    menu.Items.RemoveAt(0);
                }
                if (window.IsMeetingOn)
                {
                    menu.Items.Insert(0, new ToolStripMenuItem("Names are hidden in a meeting") { Enabled = false });
                }
                else
                {
                    window.DescribeUsages().ForEach(text => menu.Items.Insert(0, new ToolStripMenuItem(text.Replace("&", "&&")) { Enabled = false }));
                    InsertSessions(menu, window.ListSessions(), window);
                }
                FillFocus(focus, window);
                MascotMenu.FillMeeting(meeting, window);
                autoStart.Checked = AutoStart.IsEnabled();
            };
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(today);
            menu.Items.Add(weather);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(focus);
            menu.Items.Add(meeting);
            foreach (Setting setting in window.Settings.All)
            {
                menu.Items.Add(CreateChoice(setting, window.UseSetting));
            }
            menu.Items.Add(cloudScript);
            menu.Items.Add("Back to the corner", null, delegate { window.GoToCorner(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(autoStart);
            menu.Items.Add("Restart", null, delegate { window.Restart(); });
            menu.Items.Add("Exit", null, delegate { Application.Exit(); });
            fixedItems = menu.Items.Count;
            return menu;
        }

        // Puts the open sessions at the top; a click shows the window of a session
        // Input: menu, sessions, window
        // Output: none
        private static void InsertSessions(ContextMenuStrip menu, List<Status> sessions, MascotWindow window)
        {
            ToolStripMenuItem item;

            if (sessions.Count == 0)
            {
                menu.Items.Insert(0, new ToolStripMenuItem("No open sessions") { Enabled = false });
                return;
            }
            for (int i = 0; i < Math.Min(sessions.Count, MostSessions); i++)
            {
                Status status = sessions[i];

                // A single & would underline the next letter.
                item = new ToolStripMenuItem(Describe(status).Replace("&", "&&"));
                item.Click += delegate { window.Open(status); };
                menu.Items.Insert(i, item);
            }
        }

        // Describes a session in one line
        // Input: status
        // Output: text
        private static string Describe(Status status)
        {
            string time = MascotArt.Describe(status.Time);

            if (status.Mood == Mood.Waiting)
            {
                return status.Name + ": needs you, " + time;
            }
            if (status.Mood == Mood.Working || status.RunningAgents > 0)
            {
                return status.Name + (status.Work == Work.Watch && status.RunningAgents == 0 ? ": server runs, " : ": works, ") + time;
            }
            if (status.Limit != "")
            {
                return status.Name + ": " + status.Limit;
            }
            return status.Name + (status.Mood == Mood.Failed ? ": failed after " : ": done, took ") + time;
        }

        // Offers the lengths of the focus mode, or its end while it is on
        // Input: menu item, window
        // Output: none
        private static void FillFocus(ToolStripMenuItem focus, MascotWindow window)
        {
            string[] options = FocusTime.Options(DateTime.Now);

            focus.Text = window.IsFocusOn ? "Focus until " + window.FocusEnd.ToString("HH:mm") : "Focus";
            focus.Checked = window.IsFocusOn;
            focus.DropDownItems.Clear();
            for (int i = 0; i < options.Length; i++)
            {
                int option = i;

                focus.DropDownItems.Add(options[i], null, delegate { window.SetFocus(FocusTime.EndOf(option, DateTime.Now)); });
            }
            if (window.IsFocusOn)
            {
                focus.DropDownItems.Add("End now", null, delegate { window.SetFocus(DateTime.Now); });
            }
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
                    if (setting.IsList)
                    {
                        setting.Toggle(value);
                    }
                    else
                    {
                        setting.Value = value;
                    }
                    onChange(setting);
                });
            }
            choice.DropDownOpening += delegate
            {
                foreach (ToolStripMenuItem item in choice.DropDownItems)
                {
                    item.Checked = setting.IsOn(item.Text);
                }
            };
            return choice;
        }
    }
}
