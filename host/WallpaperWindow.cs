using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace FishDesk
{
    // Borderless window that shows the tank page in WebView2.
    internal class WallpaperWindow : Form
    {
        private const string HostName = "fishdesk.example";
        private readonly string contentFolder;
        private readonly WebView2 view = new WebView2();

        // Creates the window; the page loads in StartAsync
        // Input: folder that holds index.html
        // Output: none
        public WallpaperWindow(string contentFolder)
        {
            this.contentFolder = contentFolder;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.FromArgb(6, 40, 60);
            Bounds = Screen.PrimaryScreen.Bounds;
            view.Dock = DockStyle.Fill;
            view.DefaultBackgroundColor = BackColor;
            Controls.Add(view);
        }

        // Keeps focus on the active app when the wallpaper appears
        // Input: none
        // Output: always true
        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        // Starts WebView2 and opens the tank page
        // Input: none
        // Output: task that ends when navigation has started
        public async Task StartAsync()
        {
            string data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FishDesk");
            CoreWebView2Environment environment = await CoreWebView2Environment.CreateAsync(null, data, null);

            await view.EnsureCoreWebView2Async(environment);
            view.CoreWebView2.SetVirtualHostNameToFolderMapping(HostName, contentFolder, CoreWebView2HostResourceAccessKind.DenyCors);
            view.CoreWebView2.Navigate("https://" + HostName + "/index.html");
        }
    }
}
