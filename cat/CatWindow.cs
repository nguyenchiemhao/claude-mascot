using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using FishDesk;

namespace ClaudeCat
{
    // The cat on the taskbar: shows the mood, follows the mouse, can be dragged.
    internal class CatWindow : Form
    {
        // The hook finds the cat by this title
        public const string WindowTitle = "ClaudeCat.Events";
        private const int AwakeFrameMs = 50;
        private const int AsleepFrameMs = 150;
        private const double MeowSeconds = 1.6;
        private const int DragThreshold = 4;
        private static readonly string PlaceFile = Path.Combine(Log.Folder, "place.txt");
        private readonly Sessions sessions = new Sessions();
        private readonly Habits habits = new Habits(new Random());
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly Timer timer = new Timer { Interval = AwakeFrameMs };
        private readonly PauseWatcher pauses = new PauseWatcher();
        private readonly NotifyIcon tray = new NotifyIcon();
        private double fromRight;
        private double meowUntil;
        private int dragStart;
        private double dragFromRight;
        private bool isPressed;
        private bool isDragged;

        // Creates the cat at the place where the user left it
        // Input: none
        // Output: none
        public CatWindow()
        {
            Text = WindowTitle;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            Location = Screen.PrimaryScreen.Bounds.Location;
            fromRight = LoadPlace();
            tray.ContextMenuStrip = AutoStart.CreateMenu();
            tray.Icon = DrawIcon();
            tray.Text = "Claude Cat";
            tray.Visible = true;
            pauses.Changed += SetHidden;
            timer.Tick += delegate { ShowFrame(); };
        }

        // Makes the window layered, on top, and never active
        // Input: none
        // Output: window parameters
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;

                parameters.ExStyle |= Native.WS_EX_LAYERED | CatNative.WS_EX_TOPMOST | CatNative.WS_EX_TOOLWINDOW | CatNative.WS_EX_NOACTIVATE;
                return parameters;
            }
        }

        // Keeps focus on the active app when the cat appears
        // Input: none
        // Output: true
        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        // Starts the animation
        // Input: event
        // Output: none
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            ShowFrame();
            timer.Start();
        }

        // Receives hook events and refuses focus
        // Input: message
        // Output: none
        protected override void WndProc(ref Message message)
        {
            if (message.Msg == CatNative.WM_COPYDATA)
            {
                Receive((CatNative.CopyData)message.GetLParam(typeof(CatNative.CopyData)));
                message.Result = new IntPtr(1);
                return;
            }
            if (message.Msg == CatNative.WM_MOUSEACTIVATE)
            {
                message.Result = new IntPtr(CatNative.MA_NOACTIVATE);
                return;
            }
            base.WndProc(ref message);
        }

        // Starts a click or a drag
        // Input: event
        // Output: none
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                isPressed = true;
                isDragged = false;
                dragStart = Cursor.Position.X;
                dragFromRight = fromRight;
            }
        }

        // Moves the cat along the taskbar
        // Input: event
        // Output: none
        protected override void OnMouseMove(MouseEventArgs e)
        {
            int moved = Cursor.Position.X - dragStart;

            base.OnMouseMove(e);
            if (isPressed && (isDragged || Math.Abs(moved) > DragThreshold))
            {
                isDragged = true;
                fromRight = dragFromRight - moved / GetScale();
                ShowFrame();
            }
        }

        // Ends a drag, or meows after a click
        // Input: event
        // Output: none
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || !isPressed)
            {
                return;
            }
            isPressed = false;
            habits.Touch(clock.Elapsed.TotalSeconds);
            if (isDragged)
            {
                SavePlace();
            }
            else
            {
                meowUntil = clock.Elapsed.TotalSeconds + MeowSeconds;
            }
            ShowFrame();
        }

        // Releases everything on exit
        // Input: disposing
        // Output: none
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                pauses.Dispose();
                tray.Visible = false;
                tray.Dispose();
            }
            base.Dispose(disposing);
        }

        // Applies an event sent by the hook
        // Input: message data
        // Output: none
        private void Receive(CatNative.CopyData data)
        {
            HookEvent hook = null;

            if (data.Data != IntPtr.Zero && data.Size > 0)
            {
                hook = HookEvent.FromText(Marshal.PtrToStringUni(data.Data, data.Size / sizeof(char)));
            }
            if (hook != null)
            {
                sessions.Apply(hook, DateTime.UtcNow);
            }
        }

        // Hides the cat behind a full-screen app
        // Input: hidden
        // Output: none
        private void SetHidden(bool hidden)
        {
            timer.Enabled = !hidden;
            Visible = !hidden;
        }

        // Draws the cat for this moment
        // Input: none
        // Output: none
        private void ShowFrame()
        {
            double seconds = clock.Elapsed.TotalSeconds;
            Status status = sessions.Current(DateTime.UtcNow);
            Pose pose = habits.Next(status.Mood, seconds);
            float scale = GetScale();
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            Size size = new Size((int)Math.Ceiling(CatArt.Width * scale), (int)Math.Ceiling(CatArt.Height * scale));
            Point position;

            fromRight = Math.Max(0, Math.Min(fromRight, (area.Width - size.Width) / scale));
            position = new Point(area.Right - size.Width - (int)(fromRight * scale), area.Bottom - size.Height);
            timer.Interval = pose == Pose.Sleep ? AsleepFrameMs : AwakeFrameMs;
            using (Bitmap picture = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb))
            {
                using (Graphics graphics = Graphics.FromImage(picture))
                {
                    graphics.ScaleTransform(scale, scale);
                    CatArt.Draw(graphics, pose, seconds, LookAtMouse(position, scale), ChooseText(status, position, scale, seconds));
                }
                CatNative.Present(Handle, picture, position);
            }
        }

        // Finds where the mouse is, seen from the cat's eyes
        // Input: window position, scale
        // Output: gaze, -1 to 1 each way
        private static PointF LookAtMouse(Point position, float scale)
        {
            float x = Cursor.Position.X - (position.X + CatArt.Width * scale / 2);
            float y = Cursor.Position.Y - (position.Y + CatArt.Height * scale * 0.58f);
            float distance = Math.Max(120 * scale, (float)Math.Sqrt(x * x + y * y));

            return new PointF(x / distance, y / distance);
        }

        // Chooses the bubble text: a meow, or the folder while the mouse is on the cat
        // Input: status, window position, scale, time
        // Output: text, empty for no bubble
        private string ChooseText(Status status, Point position, float scale, double seconds)
        {
            RectangleF cat = new RectangleF(position.X + 50 * scale, position.Y + 45 * scale, 80 * scale, 105 * scale);

            if (seconds < meowUntil)
            {
                return "Meow!";
            }
            return status.Mood != Mood.Idle && cat.Contains(Cursor.Position) ? status.Folder : "";
        }

        // Gets the scale of the screen
        // Input: none
        // Output: 1 for 100%
        private float GetScale()
        {
            return CatNative.GetDpiForWindow(Handle) / 96f;
        }

        // Reads the place from the last run
        // Input: none
        // Output: distance from the right edge
        private static double LoadPlace()
        {
            double place;

            try
            {
                if (File.Exists(PlaceFile) && double.TryParse(File.ReadAllText(PlaceFile), NumberStyles.Float, CultureInfo.InvariantCulture, out place) && place >= 0)
                {
                    return place;
                }
            }
            catch (IOException error)
            {
                Log.Write(error.ToString());
            }
            return 0;
        }

        // Remembers the place for the next run
        // Input: none
        // Output: none
        private void SavePlace()
        {
            try
            {
                Directory.CreateDirectory(Log.Folder);
                File.WriteAllText(PlaceFile, fromRight.ToString(CultureInfo.InvariantCulture));
            }
            catch (IOException error)
            {
                Log.Write(error.ToString());
            }
        }

        // Draws the cat's face as the tray icon
        // Input: none
        // Output: icon
        private static Icon DrawIcon()
        {
            using (Bitmap bitmap = new Bitmap(32, 32))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.ScaleTransform(0.46f, 0.46f);
                graphics.TranslateTransform(-55, -46);
                CatArt.Draw(graphics, Pose.Sit, 1, PointF.Empty, "");
                return Icon.FromHandle(bitmap.GetHicon());
            }
        }
    }
}
