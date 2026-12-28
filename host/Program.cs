using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace FishDesk
{
    internal static class Program
    {
        // Starts the wallpaper app
        // Input: none
        // Output: none
        [STAThread]
        private static void Main()
        {
            string content = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "web");
            WallpaperWindow window;
            NotifyIcon tray = new NotifyIcon();

            Application.EnableVisualStyles();
            window = new WallpaperWindow(content);
            tray.Icon = SystemIcons.Application;
            tray.Text = "Fish Desk";
            tray.ContextMenuStrip = new ContextMenuStrip();
            tray.ContextMenuStrip.Items.Add("Exit", null, delegate { Application.Exit(); });
            tray.Visible = true;
            window.Load += async delegate
            {
                DesktopLayer.Attach(window.Handle, Screen.PrimaryScreen.Bounds);
                await window.StartAsync();
            };
            Application.Run(window);
            tray.Dispose();
        }
    }
}
