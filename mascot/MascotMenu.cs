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
                return menu;
            }
            // A single & would underline the next letter.
            menu.Items.Add(new ToolStripMenuItem(status.Name.Replace("&", "&&")) { Enabled = false });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Open session", null, delegate
            {
                if (!AppWindow.Open(status))
                {
                    AppWindow.OpenClaude();
                }
            });
            if (Directory.Exists(status.Path))
            {
                menu.Items.Add("Open folder", null, delegate { AppWindow.OpenFolder(status.Path); });
            }
            menu.Items.Add("Hide until the next message", null, delegate { window.Hide(status.Session); });
            return menu;
        }
    }
}
