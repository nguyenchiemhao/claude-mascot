using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;

namespace FishDesk
{
    // Hidden top-level window that owns the tray icon and the wallpaper.
    // The wallpaper itself is a child of the desktop: it gets no broadcasts and
    // is destroyed when Explorer restarts.
    internal class ControlWindow : Form
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppName = "FishDesk";
        private const int AttachTries = 10;
        private readonly string contentFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "web");
        private readonly uint taskbarCreated = Native.RegisterWindowMessage("TaskbarCreated");
        private readonly NotifyIcon tray = new NotifyIcon();
        private readonly DesktopClicks clicks;
        private readonly PauseWatcher pauses;
        private WallpaperWindow window;
        private DateTime lastCrash = DateTime.MinValue;
        private bool paused;
        private bool covered;
        private int lastTurn;

        // Creates the tray icon and opens the tank
        // Input: none
        // Output: none
        public ControlWindow()
        {
            CreateHandle();
            clicks = new DesktopClicks(Handle);
            clicks.Clicked += delegate(Point point)
            {
                if (window != null)
                {
                    window.Feed(point);
                }
            };
            pauses = new PauseWatcher();
            pauses.Changed += delegate(bool value)
            {
                paused = value;
                if (window != null)
                {
                    window.SetPaused(value);
                }
            };
            pauses.CoveredChanged += delegate(bool value)
            {
                covered = value;
                if (window != null)
                {
                    window.SetCovered(value);
                }
            };
            SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
            CreateTray();
            // Wait for the message loop: Application.Exit does nothing before it runs.
            BeginInvoke(new Action(() => OpenTank(0)));
        }

        // Never shows this window
        // Input: requested visibility
        // Output: none
        protected override void SetVisibleCore(bool value)
        {
            base.SetVisibleCore(false);
        }

        // Exits when Windows or another program closes the app
        // Input: event
        // Output: none
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            Application.Exit();
        }

        // Receives mouse input and the restart of Explorer
        // Input: message
        // Output: none
        protected override void WndProc(ref Message message)
        {
            if (message.Msg == Native.WM_INPUT && clicks != null)
            {
                clicks.Handle(message.LParam);
            }
            else if (taskbarCreated != 0 && message.Msg == (int)taskbarCreated)
            {
                Log.Write("Explorer restarted");
                OpenTank(1500);
            }
            base.WndProc(ref message);
        }

        // Releases everything on exit
        // Input: disposing
        // Output: none
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
                pauses.Dispose();
                lastTurn++;
                CloseTank();
                tray.Visible = false;
                tray.Dispose();
            }
            base.Dispose(disposing);
        }

        // Builds the tray icon and its menu
        // Input: none
        // Output: none
        private void CreateTray()
        {
            ToolStripMenuItem autoStart = new ToolStripMenuItem("Start with Windows");

            autoStart.Click += delegate { SetAutoStart(!IsAutoStart()); };
            tray.ContextMenuStrip = new ContextMenuStrip();
            tray.ContextMenuStrip.Opening += delegate { autoStart.Checked = IsAutoStart(); };
            tray.ContextMenuStrip.Items.Add(autoStart);
            tray.ContextMenuStrip.Items.Add("Exit", null, delegate { Application.Exit(); });
            tray.Icon = DrawIcon();
            tray.Text = "Fish Desk";
            tray.Visible = true;
        }

        // Draws a small orange fish
        // Input: none
        // Output: icon
        private static Icon DrawIcon()
        {
            using (Bitmap bitmap = new Bitmap(32, 32))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                graphics.FillPolygon(Brushes.OrangeRed, new[] { new Point(2, 7), new Point(13, 16), new Point(2, 25) });
                graphics.FillEllipse(Brushes.Orange, 8, 7, 23, 18);
                graphics.FillEllipse(Brushes.Black, 23, 12, 4, 4);
                return Icon.FromHandle(bitmap.GetHicon());
            }
        }

        // Tells whether the app starts with Windows
        // Input: none
        // Output: boolean
        private static bool IsAutoStart()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey))
            {
                return key != null && key.GetValue(AppName) != null;
            }
        }

        // Turns starting with Windows on or off
        // Input: enabled
        // Output: none
        private static void SetAutoStart(bool enabled)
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

        // Opens the tank behind the icons, or in a normal window if that fails.
        // A later call replaces an earlier one that is still opening.
        // Input: delay in ms
        // Output: none
        private async void OpenTank(int delay)
        {
            int turn = ++lastTurn;
            WallpaperWindow opened = null;

            CloseTank();
            try
            {
                await Task.Delay(delay);
                if (turn != lastTurn)
                {
                    return;
                }
                opened = await CreateWindowAsync(turn);
                if (turn != lastTurn)
                {
                    if (opened != null)
                    {
                        opened.Dispose();
                    }
                    return;
                }
                if (opened == null)
                {
                    Application.Exit();
                    return;
                }
                opened.Crashed += OnCrashed;
                window = opened;
                await opened.StartAsync();
                if (turn == lastTurn)
                {
                    opened.SetPaused(paused);
                    opened.SetCovered(covered);
                }
            }
            catch (Exception error)
            {
                Log.Write(error.ToString());
                if (turn != lastTurn)
                {
                    // Closing a tank that is still opening makes it throw.
                    return;
                }
                Fail(error is WebView2RuntimeNotFoundException
                    ? "Fish Desk needs the Microsoft Edge WebView2 Runtime, which is not installed."
                    : "Fish Desk could not start: " + error.Message);
            }
        }

        // Creates the wallpaper window; the desktop may not be ready at sign-in
        // Input: turn of the OpenTank call
        // Output: window, or null when it was replaced or the user declined
        private async Task<WallpaperWindow> CreateWindowAsync(int turn)
        {
            WallpaperWindow created;
            DialogResult answer;

            for (int i = 0; i < AttachTries; i++)
            {
                created = new WallpaperWindow(contentFolder, true);
                if (DesktopLayer.Attach(created.Handle, Screen.PrimaryScreen.Bounds))
                {
                    created.Show();
                    return created;
                }
                created.Dispose();
                await Task.Delay(1000);
                if (turn != lastTurn)
                {
                    return null;
                }
            }

            Log.Write("Could not attach behind the desktop icons");
            answer = MessageBox.Show("This version of Windows does not let Fish Desk sit behind the desktop icons. Open the tank in a normal window instead?", "Fish Desk", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (answer != DialogResult.Yes)
            {
                return null;
            }
            created = new WallpaperWindow(contentFolder, false);
            created.FormClosed += delegate { Application.Exit(); };
            created.Show();
            return created;
        }

        // Closes the tank window if there is one
        // Input: none
        // Output: none
        private void CloseTank()
        {
            WallpaperWindow closing = window;

            window = null;
            if (closing != null)
            {
                closing.Dispose();
            }
        }

        // Reopens a crashed tank once a minute at most
        // Input: none
        // Output: none
        private void OnCrashed()
        {
            bool isRepeated = DateTime.UtcNow - lastCrash < TimeSpan.FromMinutes(1);

            lastCrash = DateTime.UtcNow;
            if (isRepeated)
            {
                Fail("The fish tank keeps crashing. Details are in " + Path.Combine(Log.Folder, "log.txt"));
                return;
            }
            OpenTank(1000);
        }

        // Fits the wallpaper to the new screen size
        // Input: sender, event
        // Output: none
        private void OnDisplayChanged(object sender, EventArgs e)
        {
            if (window != null && window.IsWallpaper)
            {
                DesktopLayer.Attach(window.Handle, Screen.PrimaryScreen.Bounds);
            }
        }

        // Shows an error and exits
        // Input: message
        // Output: none
        private static void Fail(string message)
        {
            Log.Write(message);
            MessageBox.Show(message, "Fish Desk", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Exit();
        }
    }
}
