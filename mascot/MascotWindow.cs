using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using FishDesk;

namespace ClaudeMascot
{
    // The mascots on the taskbar: one for each busy session, or a single idle one.
    internal class MascotWindow : Form
    {
        // The hook finds the app by this title
        public const string WindowTitle = "ClaudeMascot.Events";
        private const int AwakeFrameMs = 50;
        private const int AsleepFrameMs = 150;
        private const double GreetSeconds = 1.6;
        private const int MostSessions = 5;
        private const int AgentsOverlap = 12;
        // Room for the text above a single small mascot
        private const int LeastWidth = 400;
        private const int DragThreshold = 4;
        private static readonly string PlaceFile = Path.Combine(Log.Folder, "place.txt");
        private readonly Sessions sessions = new Sessions();
        private readonly Habits habits = new Habits(new Random());
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly Timer timer = new Timer { Interval = AwakeFrameMs };
        private readonly PauseWatcher pauses = new PauseWatcher();
        private readonly NotifyIcon tray = new NotifyIcon();
        private double fromRight;
        private double greetUntil;
        private int dragStart;
        private double dragFromRight;
        private bool isPressed;
        private bool isDragged;

        // Creates the window at the place where the user left it
        // Input: none
        // Output: none
        public MascotWindow()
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
            tray.Text = "Claude Mascot";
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

                parameters.ExStyle |= Native.WS_EX_LAYERED | MascotNative.WS_EX_TOPMOST | MascotNative.WS_EX_TOOLWINDOW | MascotNative.WS_EX_NOACTIVATE;
                return parameters;
            }
        }

        // Keeps focus on the active app when the mascot appears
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
            if (message.Msg == MascotNative.WM_COPYDATA)
            {
                Receive((MascotNative.CopyData)message.GetLParam(typeof(MascotNative.CopyData)));
                message.Result = new IntPtr(1);
                return;
            }
            if (message.Msg == MascotNative.WM_MOUSEACTIVATE)
            {
                message.Result = new IntPtr(MascotNative.MA_NOACTIVATE);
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

        // Moves the mascots along the taskbar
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

        // Ends a drag, or greets after a click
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
                greetUntil = clock.Elapsed.TotalSeconds + GreetSeconds;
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
        private void Receive(MascotNative.CopyData data)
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

        // Hides the mascots behind a full-screen app
        // Input: hidden
        // Output: none
        private void SetHidden(bool hidden)
        {
            timer.Enabled = !hidden;
            Visible = !hidden;
        }

        // Draws all mascots for this moment, the first one on the right
        // Input: none
        // Output: none
        private void ShowFrame()
        {
            double seconds = clock.Elapsed.TotalSeconds;
            List<Status> shown = sessions.Visible(DateTime.UtcNow, MostSessions);
            float screenScale = GetScale();
            float scale = screenScale * MascotArt.Zoom;
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            int width = Math.Max(LeastWidth, shown.Sum(status => MascotArt.Width + MascotArt.AgentsWidth(status.Agents.Count)));
            Size size = new Size((int)Math.Ceiling(width * scale), (int)Math.Ceiling(MascotArt.Height * scale));
            double place = Math.Max(0, Math.Min(fromRight, (area.Width - size.Width) / screenScale));
            Point position = new Point(area.Right - size.Width - (int)(place * screenScale), area.Bottom - size.Height);
            bool isAsleep = false;
            float x = width;

            using (Bitmap picture = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb))
            {
                using (Graphics graphics = Graphics.FromImage(picture))
                {
                    foreach (Status status in shown)
                    {
                        x -= MascotArt.Width + MascotArt.AgentsWidth(status.Agents.Count);
                        isAsleep = DrawSession(graphics, status, new PointF(position.X + x * scale, position.Y), x, scale, seconds);
                    }
                    graphics.ResetTransform();
                    graphics.ScaleTransform(scale, scale);
                    DrawText(graphics, shown, position, scale, width);
                }
                MascotNative.Present(Handle, picture, position);
            }
            timer.Interval = isAsleep && shown.Count == 1 ? AsleepFrameMs : AwakeFrameMs;
        }

        // Draws one session: its mascot with the agents on the right
        // Input: graphics, status, place on the screen, place in the picture, scale, time
        // Output: true when it sleeps
        private bool DrawSession(Graphics graphics, Status status, PointF corner, float x, float scale, double seconds)
        {
            Pose pose = habits.Next(status.Mood, seconds);

            graphics.ResetTransform();
            graphics.ScaleTransform(scale, scale);
            graphics.TranslateTransform(x, 0);
            MascotArt.Draw(graphics, pose, seconds + x * 0.01, LookAtMouse(corner, scale), status.Look);
            graphics.TranslateTransform(MascotArt.Width - AgentsOverlap, 0);
            MascotArt.DrawAgents(graphics, status.Agents, seconds);
            return pose == Pose.Sleep && status.Agents.Count == 0;
        }

        // Finds where the mouse is, seen from the eyes of a mascot
        // Input: its place on the screen, scale
        // Output: gaze, -1 to 1 each way
        private static PointF LookAtMouse(PointF corner, float scale)
        {
            float x = Cursor.Position.X - (corner.X + MascotArt.Width * scale / 2);
            float y = Cursor.Position.Y - (corner.Y + MascotArt.Height * scale * 0.7f);
            float distance = Math.Max(120 * scale, (float)Math.Sqrt(x * x + y * y));

            return new PointF(x / distance, y / distance);
        }

        // Draws a greeting after a click, or the folder of the session under the mouse
        // Input: graphics, statuses, window position, scale, picture width
        // Output: none
        private void DrawText(Graphics graphics, List<Status> shown, Point position, float scale, int width)
        {
            float mouseX = (Cursor.Position.X - position.X) / scale;
            float mouseY = (Cursor.Position.Y - position.Y) / scale;
            bool isInside = mouseY >= MascotArt.Height / 2 && mouseY < MascotArt.Height;
            bool isGreeting = clock.Elapsed.TotalSeconds < greetUntil;
            float right = width;
            float left;

            foreach (Status status in shown)
            {
                left = right - MascotArt.Width - MascotArt.AgentsWidth(status.Agents.Count);
                if (isInside && mouseX >= left && mouseX < right)
                {
                    if (isGreeting || status.Folder != "")
                    {
                        MascotArt.DrawBubble(graphics, isGreeting ? "Hi!" : Describe(status), left + MascotArt.Width / 2f, width);
                    }
                    return;
                }
                right = left;
            }
        }

        // Describes a session in a few words
        // Input: status
        // Output: text
        private static string Describe(Status status)
        {
            return status.RunningAgents == 0 ? status.Folder : status.Folder + ", " + status.RunningAgents + (status.RunningAgents == 1 ? " agent" : " agents");
        }

        // Gets the scale of the screen
        // Input: none
        // Output: 1 for 100%
        private float GetScale()
        {
            return MascotNative.GetDpiForWindow(Handle) / 96f;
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

        // Draws the mascot as the tray icon
        // Input: none
        // Output: icon
        private static Icon DrawIcon()
        {
            using (Bitmap bitmap = new Bitmap(32, 32))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.ScaleTransform(0.33f, 0.33f);
                graphics.TranslateTransform(-14, -100);
                MascotArt.Draw(graphics, Pose.Sit, 1, PointF.Empty, -1);
                return Icon.FromHandle(bitmap.GetHicon());
            }
        }
    }
}
