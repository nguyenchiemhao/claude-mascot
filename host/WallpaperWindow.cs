using System;
using System.Drawing;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace FishDesk
{
    // Window that shows the tank page in WebView2.
    internal class WallpaperWindow : Form
    {
        private const string Origin = "https://fishdesk.example/";
        private readonly string contentFolder;
        private readonly WebView2 view = new WebView2();
        private bool covered;

        // True when the window belongs behind the desktop icons
        public bool IsWallpaper { get; private set; }

        // Raised when the page's browser process has stopped working
        public event Action Crashed;

        // Creates the window; the page loads in StartAsync
        // Input: folder that holds index.html, false for a normal window
        // Output: none
        public WallpaperWindow(string contentFolder, bool isWallpaper)
        {
            this.contentFolder = contentFolder;
            IsWallpaper = isWallpaper;
            Text = "Fish Desk";
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.FromArgb(6, 40, 60);
            if (isWallpaper)
            {
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.Manual;
                Bounds = Screen.PrimaryScreen.Bounds;
            }
            else
            {
                ClientSize = new Size(1280, 720);
                StartPosition = FormStartPosition.CenterScreen;
            }
            view.Dock = DockStyle.Fill;
            view.DefaultBackgroundColor = BackColor;
            Controls.Add(view);
        }

        // Keeps focus on the active app when the wallpaper appears
        // Input: none
        // Output: true for the wallpaper
        protected override bool ShowWithoutActivation
        {
            get { return IsWallpaper; }
        }

        // Starts WebView2 and opens the tank page
        // Input: none
        // Output: task that ends when navigation has started
        public async Task StartAsync()
        {
            CoreWebView2Environment environment = await CoreWebView2Environment.CreateAsync(null, Log.Folder, null);
            CoreWebView2 core;

            await view.EnsureCoreWebView2Async(environment);
            core = view.CoreWebView2;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.AreBrowserAcceleratorKeysEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.NewWindowRequested += (sender, e) => e.Handled = true;
            core.NavigationStarting += (sender, e) => e.Cancel = !e.Uri.StartsWith(Origin, StringComparison.OrdinalIgnoreCase);
            core.ProcessFailed += OnProcessFailed;
            core.NavigationCompleted += delegate { SendCovered(); };
            core.SetVirtualHostNameToFolderMapping(new Uri(Origin).Host, contentFolder, CoreWebView2HostResourceAccessKind.DenyCors);
            core.Navigate(Origin + "index.html");
        }

        // Drops food at a point on the screen
        // Input: point in physical screen pixels
        // Output: none
        public void Feed(Point screenPoint)
        {
            Point point = PointToClient(screenPoint);

            if (view.CoreWebView2 == null || ClientSize.Width == 0 || ClientSize.Height == 0)
            {
                return;
            }
            view.CoreWebView2.PostWebMessageAsJson(
                "{\"type\":\"feed\",\"x\":" + ShareOf(point.X, ClientSize.Width) + ",\"y\":" + ShareOf(point.Y, ClientSize.Height) + "}");
        }

        // Formats a position as a share of a length
        // Input: position, length in pixels
        // Output: JSON number
        private static string ShareOf(int position, int length)
        {
            return ((double)position / length).ToString("F5", CultureInfo.InvariantCulture);
        }

        // Hides the page, which makes it save and stop drawing, or shows it again
        // Input: paused
        // Output: none
        public void SetPaused(bool paused)
        {
            view.Visible = !paused;
        }

        // Stops drawing while the tank lives on behind a maximized window
        // Input: covered
        // Output: none
        public void SetCovered(bool covered)
        {
            this.covered = covered;
            SendCovered();
        }

        // Tells the page whether it is covered
        // Input: none
        // Output: none
        private void SendCovered()
        {
            if (view.CoreWebView2 != null)
            {
                view.CoreWebView2.PostWebMessageAsJson("{\"type\":\"covered\",\"value\":" + (covered ? "true" : "false") + "}");
            }
        }

        // Reports crashes that leave the page unusable
        // Input: sender, event
        // Output: none
        private void OnProcessFailed(object sender, CoreWebView2ProcessFailedEventArgs e)
        {
            bool isFatal = e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited || e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessExited;

            Log.Write("WebView2 process failed: " + e.ProcessFailedKind);
            if (isFatal && Crashed != null && IsHandleCreated)
            {
                // Leave the event first: the window cannot be closed inside it.
                BeginInvoke(Crashed);
            }
        }
    }
}
