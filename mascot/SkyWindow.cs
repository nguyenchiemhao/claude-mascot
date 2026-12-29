using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace ClaudeMascot
{
    // The sky in front of the mascots. The mouse goes through it.
    internal class SkyWindow : Form
    {
        private readonly WeatherService service = new WeatherService();
        private readonly Settings settings;

        // Creates the window
        // Input: settings of the user
        // Output: none
        public SkyWindow(Settings settings)
        {
            this.settings = settings;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            Location = Screen.PrimaryScreen.Bounds.Location;
        }

        // Makes the window layered, on top, never active and open for the mouse
        // Input: none
        // Output: window parameters
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;

                parameters.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TRANSPARENT | Native.WS_EX_TOPMOST | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE;
                return parameters;
            }
        }

        // Keeps focus on the active app when the sky appears
        // Input: none
        // Output: true
        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        // Tells whether the user wants a sky
        public bool IsWanted
        {
            get { return settings.Weather.Value != Sky.Off; }
        }

        // What the mascots wear for this sky, nothing without a sky
        public Gear Gear
        {
            get { return IsWanted ? Now().Gear : Gear.None; }
        }

        // The season, even without a sky
        public Season Season
        {
            get { return Now().Season; }
        }

        // Describes the sky of this moment
        // Input: none
        // Output: sky
        private Sky Now()
        {
            string option = settings.Weather.Value;

            return Sky.At(DateTime.Now, option, service.Current(option));
        }

        // Describes the real weather for the menu; the service asks to be named
        // Input: none
        // Output: text, the problem when there is no report, empty without both
        public string Describe()
        {
            WeatherReport report = service.Current(settings.Weather.Value);

            if (report == null)
            {
                return service.Problem == "" ? "" : settings.Weather.Value + ": " + service.Problem;
            }
            return settings.Weather.Value + ": " + report.Temperature + "\u00B0C, " + report.Weather.ToString().ToLowerInvariant() + " (Open-Meteo.com)";
        }

        // Draws the sky over the picture of the mascots
        // Input: place and size of that picture, scale, time in seconds, what else to draw
        // in the units of the sky
        // Output: none
        public void ShowFrame(Point corner, int width, float scale, double seconds, Action<Graphics> drawMore)
        {
            int above = (int)Math.Ceiling(SkyArt.Height * scale);
            int height = above + (int)Math.Ceiling(MascotArt.Height * scale);

            if (!IsWanted)
            {
                Hide();
                return;
            }
            if (!Visible)
            {
                Show();
            }
            using (Bitmap picture = new Bitmap(width, height, PixelFormat.Format32bppPArgb))
            {
                using (Graphics graphics = Graphics.FromImage(picture))
                {
                    graphics.ScaleTransform(scale, scale);
                    SkyArt.Draw(graphics, width / scale, height / scale, Now(), seconds);
                    drawMore(graphics);
                }
                Native.Present(Handle, picture, new Point(corner.X, corner.Y - above));
            }
        }
    }
}
