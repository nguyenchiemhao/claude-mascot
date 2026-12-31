using System;
using System.IO;
using System.Windows.Forms;

namespace ClaudeMascot
{
    // Menu of one mascot, after a right click on it.
    internal static class MascotMenu
    {
        // Builds the menu
        // Input: session, without an id for the idle mascot; window of the mascots
        // Output: menu
        public static ContextMenuStrip Create(Status status, MascotWindow window)
        {
            ContextMenuStrip menu = new ContextMenuStrip();

            if (status.Session == "")
            {
                menu.Items.Add("Open Claude", null, delegate { AppWindow.OpenClaude(); });
                menu.Items.Add(CreateMeeting(window));
                return menu;
            }
            if (!window.IsMeetingOn)
            {
                // A single & would underline the next letter.
                menu.Items.Add(new ToolStripMenuItem(status.Name.Replace("&", "&&")) { Enabled = false });
                menu.Items.Add(new ToolStripSeparator());
            }
            menu.Items.Add("Open session", null, delegate
            {
                if (!window.Open(status))
                {
                    AppWindow.OpenClaude();
                }
            });
            if (Directory.Exists(status.Path))
            {
                menu.Items.Add("Open folder", null, delegate { AppWindow.OpenFolder(status.Path); });
            }
            menu.Items.Add("Hide until the next message", null, delegate { window.Hide(status.Session); });
            menu.Items.Add(CreateMeeting(window));
            return menu;
        }

        // Builds the choice of the meeting mode
        // Input: window of the mascots
        // Output: menu item
        private static ToolStripMenuItem CreateMeeting(MascotWindow window)
        {
            ToolStripMenuItem meeting = new ToolStripMenuItem();

            FillMeeting(meeting, window);
            return meeting;
        }

        // Offers the lengths of the meeting mode, or its end while it is on
        // Input: menu item, window of the mascots
        // Output: none
        public static void FillMeeting(ToolStripMenuItem meeting, MascotWindow window)
        {
            meeting.Text = window.IsMeetingOn ? window.DescribeMeeting() : "Meeting mode";
            meeting.Checked = window.IsMeetingOn;
            meeting.DropDownItems.Clear();
            for (int i = 0; i < FocusTime.MeetingOptions.Length; i++)
            {
                int option = i;

                meeting.DropDownItems.Add(FocusTime.MeetingOptions[i], null, delegate { window.SetMeeting(FocusTime.MeetingEndOf(option, DateTime.Now)); });
            }
            if (window.IsMeetingOn)
            {
                meeting.DropDownItems.Add("End now", null, delegate { window.SetMeeting(DateTime.Now); });
            }
        }
    }
}
