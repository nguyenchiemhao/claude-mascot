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
        private const double StrokeSeconds = 3;
        private const int HotkeyId = 1;
        private const double NoticeSeconds = 2.5;
        private const int MostSessions = 5;
        // Room for the text above a single small mascot, and for a question
        private const int LeastWidth = 400;
        private const int QuestionWidth = 640;
        private const double BubbleSeconds = 2.5;
        private const int DragThreshold = 4;
        private static readonly string PlaceFile = Path.Combine(Log.Folder, "place.txt");
        private static readonly string DayFile = Path.Combine(Log.Folder, "day.txt");
        private static readonly string SettingsFile = Path.Combine(Log.Folder, "settings.txt");
        private static readonly string StateFile = Path.Combine(Log.Folder, "sessions.json");
        private static readonly string FocusFile = Path.Combine(Log.Folder, "focus.txt");
        private static readonly string MeetingFile = Path.Combine(Log.Folder, "meeting.txt");
        // Name of the cloud channel, then the last message that was read
        private static readonly string CloudFile = Path.Combine(Log.Folder, "cloud.txt");
        private static readonly TimeSpan LateNews = TimeSpan.FromMinutes(1);
        private readonly Sessions sessions = new Sessions();
        private readonly UsageWatcher usageWatcher = new UsageWatcher();
        // Clouds of this frame and of the last one, with their middle in the picture and
        // their text
        private List<Tuple<PointF, string>> clouds = new List<Tuple<PointF, string>>();
        private List<Tuple<PointF, string>> lastClouds = new List<Tuple<PointF, string>>();
        private readonly Habits habits = new Habits(new Random());
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly Timer timer = new Timer { Interval = AwakeFrameMs };
        private readonly PauseWatcher pauses = new PauseWatcher();
        private readonly BreakTime breaks = new BreakTime();
        private static readonly TimeSpan AwayTime = TimeSpan.FromMinutes(1);
        // Goes on behind a full-screen app, unlike the animation
        private readonly Timer breakTimer = new Timer { Interval = 1000 };
        private readonly SkyWindow sky;
        private readonly NotifyIcon tray = new NotifyIcon();
        // Distance from the end of the taskbar that the user has chosen
        private double fromSide;
        private double greetUntil;
        private int dragStart;
        private double dragFromSide;
        private bool isPressed;
        private bool isDragged;
        private List<Status> frame = new List<Status>();
        private Point framePosition;
        private float frameScale = 1;
        private int frameWidth;
        // Right edge of the first mascot
        private float frameRight;
        // What the mascots say on their own: the middle, the jump and the text of each
        private readonly List<Tuple<float, float, string>> bubbles = new List<Tuple<float, float, string>>();
        // When the mascot last had something to do
        private double lastBusy;
        private readonly Stroking stroking = new Stroking();
        // Session that the mouse strokes in this frame, or null
        private string stroked;
        // Until when the cat enjoys a stroke
        private double strokedUntil;
        // Menu of the last mascot that got a right click
        private ContextMenuStrip mascotMenu;
        private string cloudTopic = "";
        // Listens to cloud sessions, null while they are off
        private CloudListener cloud;
        // Answer to the hotkey when there is nothing to open
        private string notice = "";
        private double noticeUntil;

        // What the user has chosen in the menu
        public readonly Settings Settings = Settings.FromText(ReadSaved(SettingsFile));

        // Local time when the focus mode ends
        public DateTime FocusEnd { get; private set; }

        // Tells whether the user wants to work in peace
        public bool IsFocusOn
        {
            get { return DateTime.Now < FocusEnd; }
        }

        // Local time when the meeting mode ends
        private DateTime meetingEnd;

        // Tells whether others may see the screen, so that no name or text may show
        public bool IsMeetingOn
        {
            get { return DateTime.Now < meetingEnd; }
        }

        // Tells whether to make no sound and not to beg
        private bool IsQuiet
        {
            get { return IsFocusOn || IsMeetingOn; }
        }

        // True when the app should start again after this window has closed
        public bool IsRestarting { get; private set; }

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
            double.TryParse(ReadSaved(PlaceFile), NumberStyles.Float, CultureInfo.InvariantCulture, out fromSide);
            sessions.Today = Day.FromText(ReadSaved(DayFile));
            sessions.Restore(ReadSaved(StateFile), AppWindow.IsRunning);
            FocusEnd = FocusTime.FromText(ReadSaved(FocusFile));
            meetingEnd = FocusTime.FromText(ReadSaved(MeetingFile));
            habits.Favourite = Settings.RestPose;
            sessions.Ways = Settings.ChosenWays;
            sky = new SkyWindow(Settings);
            AddOwnedForm(sky);
            tray.ContextMenuStrip = TrayMenu.Create(this);
            tray.Icon = DrawIcon();
            tray.Text = "Claude Mascot";
            tray.Visible = true;
            pauses.Changed += SetHidden;
            timer.Tick += delegate { ShowFrame(); };
            breakTimer.Tick += delegate
            {
                TimeSpan idle = Native.IdleTime();

                breaks.Update(DateTime.UtcNow, idle);
                // Nobody reads a window while the user is away.
                sessions.See(status => idle < AwayTime && AppWindow.IsInFront(status), AppWindow.IsRunning);
                Native.KeepAwake(Settings.Awake.Value != "Off" && sessions.IsWorking(DateTime.UtcNow));
                if (sessions.Resume(DateTime.UtcNow, AppWindow.IsRunning))
                {
                    PlayNews("");
                    SaveSessions();
                }
            };
            breakTimer.Start();
        }

        // Makes the window layered, on top, and never active
        // Input: none
        // Output: window parameters
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;

                parameters.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOPMOST | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE;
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
            UseCloud();
        }

        // Starts or stops to follow cloud sessions, as the user has chosen
        // Input: none
        // Output: none
        private void UseCloud()
        {
            string[] saved = ReadSaved(CloudFile).Split('\n');

            if (cloud != null)
            {
                cloud.Dispose();
                cloud = null;
            }
            if (!Settings.IsCloudOn)
            {
                sessions.ForgetCloud();
                return;
            }
            cloudTopic = saved[0].Trim();
            if (cloudTopic == "")
            {
                cloudTopic = CloudListener.CreateTopic();
                Save(CloudFile, cloudTopic);
            }
            cloud = new CloudListener(cloudTopic, saved.Length > 1 ? saved[1].Trim() : "", ReceiveCloud);
        }

        // Takes news of a cloud session from the thread that listens
        // Input: news
        // Output: none
        private void ReceiveCloud(CloudNews news)
        {
            try
            {
                BeginInvoke((Action)delegate
                {
                    DateTime now = DateTime.UtcNow;
                    bool isLate = now - news.Time > LateNews;

                    if (!Settings.IsCloudOn)
                    {
                        return;
                    }
                    Use(news.Hook, isLate ? news.Time : now, !isLate);
                    Save(CloudFile, cloudTopic + "\n" + news.Id);
                });
            }
            catch (InvalidOperationException error)
            {
                // The window closes just now; the next run reads this message again.
                Log.Write("Cloud sessions: " + error.Message);
            }
        }

        // Puts the script for the cloud environment on the clipboard
        // Input: none
        // Output: none
        public void CopyCloudScript()
        {
            try
            {
                using (StreamReader reader = new StreamReader(typeof(MascotWindow).Assembly.GetManifestResourceStream("cloud-setup.sh")))
                {
                    Clipboard.SetText(reader.ReadToEnd().Replace("__TOPIC__", cloudTopic));
                }
                tray.ShowBalloonTip(5000, "Claude Mascot", "Paste the script into Setup script of your cloud environment at claude.ai/code, and allow the domain ntfy.sh there.", ToolTipIcon.Info);
            }
            catch (ExternalException error)
            {
                Log.Write(error.ToString());
                tray.ShowBalloonTip(5000, "Claude Mascot", "Another app uses the clipboard. Please try again.", ToolTipIcon.Warning);
            }
        }

        // Asks Windows for the hotkey as soon as there is a window
        // Input: event
        // Output: none
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UseHotkey();
        }

        // Replaces the hotkey by the chosen one, and tells when another app has it
        // Input: none
        // Output: none
        private void UseHotkey()
        {
            uint modifiers;
            uint key;

            Native.UnregisterHotKey(Handle, HotkeyId);
            if (Settings.TryGetHotkey(out modifiers, out key) && !Native.RegisterHotKey(Handle, HotkeyId, modifiers | Native.MOD_NOREPEAT, key))
            {
                Log.Write("Hotkey " + Settings.Hotkey.Value + " failed: " + Marshal.GetLastWin32Error());
                tray.ShowBalloonTip(5000, "Claude Mascot", Settings.Hotkey.Value + " belongs to another app. Choose another hotkey in this menu.", ToolTipIcon.Warning);
            }
        }

        // Opens the session that has waited longest for the user
        // Input: none
        // Output: none
        private void OpenNextWaiting()
        {
            Status status = sessions.NextWaiting(DateTime.UtcNow, AppWindow.IsRunning);

            if (status == null || !Open(status))
            {
                notice = status == null ? "Nobody waits for you" : "No window for " + status.Name;
                noticeUntil = clock.Elapsed.TotalSeconds + NoticeSeconds;
            }
        }

        // Receives hook events and the hotkey, and refuses focus
        // Input: message
        // Output: none
        protected override void WndProc(ref Message message)
        {
            if (message.Msg == Native.WM_COPYDATA)
            {
                Receive((Native.CopyData)message.GetLParam(typeof(Native.CopyData)));
                message.Result = new IntPtr(1);
                return;
            }
            if (message.Msg == Native.WM_HOTKEY)
            {
                OpenNextWaiting();
                return;
            }
            if (message.Msg == Native.WM_MOUSEACTIVATE)
            {
                message.Result = new IntPtr(Native.MA_NOACTIVATE);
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
                dragFromSide = fromSide;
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
                fromSide = dragFromSide + (Settings.IsLeft ? moved : -moved) / GetScale();
                ShowFrame();
            }
        }

        // Ends a drag. A click on a mascot or its agents opens their session,
        // or Claude when there is none; without an app for it the mascot only greets.
        // The cat likes a click.
        // Input: event
        // Output: none
        protected override void OnMouseUp(MouseEventArgs e)
        {
            AgentStatus agent;
            float middle;
            Status status;

            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Right)
            {
                ShowMenu();
                return;
            }
            if (e.Button != MouseButtons.Left || !isPressed)
            {
                return;
            }
            isPressed = false;
            if (!isDragged && IsCatUnderMouse())
            {
                StrokeCat();
                return;
            }
            habits.Touch(clock.Elapsed.TotalSeconds);
            if (isDragged)
            {
                Save(PlaceFile, fromSide.ToString(CultureInfo.InvariantCulture));
            }
            else
            {
                status = FindUnderMouse(out agent, out middle);
                if (status != null && (Open(status) || AppWindow.OpenClaude()))
                {
                    return;
                }
                greetUntil = clock.Elapsed.TotalSeconds + GreetSeconds;
            }
            ShowFrame();
        }

        // Shows the menu of the mascot under the mouse
        // Input: none
        // Output: none
        private void ShowMenu()
        {
            AgentStatus agent;
            float middle;
            Status status = FindUnderMouse(out agent, out middle);
            IntPtr previous = Native.GetForegroundWindow();

            if (status == null || IsCatUnderMouse())
            {
                return;
            }
            if (mascotMenu != null)
            {
                mascotMenu.Dispose();
            }
            mascotMenu = MascotMenu.Create(status, this);
            mascotMenu.Closed += (sender, e) =>
            {
                if (e.CloseReason == ToolStripDropDownCloseReason.ItemClicked || e.CloseReason == ToolStripDropDownCloseReason.Keyboard)
                {
                    Native.SetForegroundWindow(previous);
                }
            };
            // Without the focus the menu would not notice a click on another app.
            Native.SetForegroundWindow(Handle);
            mascotMenu.Show(Cursor.Position);
        }

        // Opens a session, whose work the user then has seen
        // Input: status
        // Output: false when there is nothing to show
        public bool Open(Status status)
        {
            sessions.See(status.Session);
            SaveSessions();
            return AppWindow.Open(status);
        }

        // Hides a session until the user writes to it again
        // Input: session id
        // Output: none
        public void Hide(string session)
        {
            sessions.Hide(session);
            SaveSessions();
            ShowFrame();
        }

        // Tells whether the mouse is on the cat
        // Input: none
        // Output: boolean
        private bool IsCatUnderMouse()
        {
            float x = (Cursor.Position.X - framePosition.X) / frameScale;
            float y = (Cursor.Position.Y - framePosition.Y) / frameScale;

            // The cat counts from its own side, and the area of the mascot is LeastWidth.
            x = Settings.IsLeft ? LeastWidth - x : x - frameWidth + LeastWidth;
            return CatArt.IsAt(x, y, clock.Elapsed.TotalSeconds - lastBusy, frameWidth - LeastWidth);
        }

        // Lets the cat meow and show hearts
        // Input: none
        // Output: none
        private void StrokeCat()
        {
            strokedUntil = clock.Elapsed.TotalSeconds + StrokeSeconds;
            if (Settings.Sound.Value != "Off" && !IsQuiet)
            {
                Chime.PlayFile(Chime.CreateMeow(Settings.Loudness));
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
                SaveSessions();
                if (cloud != null)
                {
                    cloud.Dispose();
                }
                if (mascotMenu != null)
                {
                    mascotMenu.Dispose();
                }
                timer.Dispose();
                breakTimer.Dispose();
                pauses.Dispose();
                tray.Visible = false;
                tray.Dispose();
            }
            base.Dispose(disposing);
        }

        // Applies an event sent by the hook
        // Input: message data
        // Output: none
        private void Receive(Native.CopyData data)
        {
            HookEvent hook = null;

            if (data.Data != IntPtr.Zero && data.Size > 0)
            {
                hook = HookEvent.FromText(Marshal.PtrToStringUni(data.Data, data.Size / sizeof(char)));
            }
            if (hook != null)
            {
                Use(hook, DateTime.UtcNow, true);
            }
        }

        // Applies an event, with a sound when it matters now
        // Input: event, when it happened, whether that was just now
        // Output: none
        private void Use(HookEvent hook, DateTime time, bool isFresh)
        {
            Mood? news = sessions.Apply(hook, time);

            if (news != null && isFresh)
            {
                PlayNews(news == Mood.Done ? Settings.Cheer.Value : "");
            }
            SaveSessions();
        }

        // Plays the sound for news, unless it would disturb
        // Input: cheering sound, empty for the plain one
        // Output: none
        private void PlayNews(string cheer)
        {
            if (Visible && !IsQuiet)
            {
                Chime.Play(Settings.Sound.Value, Settings.Loudness, cheer);
            }
        }

        // Saves the sessions together with the totals that belong to them
        // Input: none
        // Output: none
        private void SaveSessions()
        {
            Save(DayFile, sessions.Today.ToText());
            Save(StateFile, sessions.ToText());
        }

        // Describes the day for the menu
        // Input: none
        // Output: text
        public string DescribeDay()
        {
            return sessions.Today.Describe();
        }

        // Describes the real weather for the menu
        // Input: none
        // Output: text, empty when no city is chosen
        public string DescribeWeather()
        {
            return sky.Describe();
        }

        // Lists the open sessions for the menu
        // Input: none
        // Output: statuses
        public List<Status> ListSessions()
        {
            return sessions.List(DateTime.UtcNow, AppWindow.IsRunning);
        }

        // Starts or ends the focus mode
        // Input: local time when it ends
        // Output: none
        public void SetFocus(DateTime end)
        {
            FocusEnd = end;
            Save(FocusFile, FocusTime.ToText(end));
        }

        // Starts or ends the meeting mode
        // Input: local time when it ends
        // Output: none
        public void SetMeeting(DateTime end)
        {
            meetingEnd = end;
            Save(MeetingFile, FocusTime.ToText(end));
            ShowFrame();
        }

        // Tells until when the meeting mode lasts
        // Input: none
        // Output: text
        public string DescribeMeeting()
        {
            return "Meeting until " + meetingEnd.ToString("HH:mm");
        }

        // Applies and saves a setting that has changed
        // Input: setting
        // Output: none
        public void UseSetting(Setting setting)
        {
            Save(SettingsFile, Settings.ToText());
            if (setting == Settings.Sound || setting == Settings.Volume)
            {
                Chime.Play(Settings.Sound.Value, Settings.Loudness, "");
            }
            if (setting == Settings.Cheer)
            {
                Chime.Play(Settings.Sound.Value, Settings.Loudness, Settings.Cheer.Value);
            }
            if (setting == Settings.Side)
            {
                GoToCorner();
            }
            if (setting == Settings.Cloud)
            {
                UseCloud();
            }
            if (setting == Settings.Hotkey)
            {
                UseHotkey();
            }
            if (setting == Settings.Ways)
            {
                sessions.Ways = Settings.ChosenWays;
            }
            if (setting == Settings.Rest)
            {
                habits.Favourite = Settings.RestPose;
                habits.Touch(clock.Elapsed.TotalSeconds);
            }
        }

        // Moves the mascots back to their end of the taskbar
        // Input: none
        // Output: none
        public void GoToCorner()
        {
            fromSide = 0;
            Save(PlaceFile, "0");
        }

        // Closes the app and lets it start again
        // Input: none
        // Output: none
        public void Restart()
        {
            IsRestarting = true;
            Close();
        }

        // Hides the mascots behind a full-screen app
        // Input: hidden
        // Output: none
        private void SetHidden(bool hidden)
        {
            timer.Enabled = !hidden;
            Visible = !hidden;
            sky.Visible = !hidden && sky.IsWanted;
        }

        // Draws all mascots for this moment, from right to left
        // Input: none
        // Output: none
        private void ShowFrame()
        {
            double seconds = clock.Elapsed.TotalSeconds;
            List<Status> shown = sessions.Visible(DateTime.UtcNow, MostSessions, Settings.IsLeft);
            float screenScale = GetScale();
            float scale = screenScale * MascotArt.Zoom * Settings.Scale;
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            int rowWidth = shown.Sum(status => MascotArt.WidthOf(status));
            int skyWidth = Math.Max(LeastWidth, rowWidth);
            int width = shown.Any(status => status.Question != "") ? Math.Max(QuestionWidth, skyWidth) : skyWidth;
            Size size = new Size((int)Math.Ceiling(width * scale), (int)Math.Ceiling(MascotArt.Height * scale));
            double place = Math.Max(0, Math.Min(fromSide, (area.Width - size.Width) / screenScale));
            int left = Settings.IsLeft ? area.Left + (int)(place * screenScale) : area.Right - size.Width - (int)(place * screenScale);
            Point position = new Point(left, area.Bottom - size.Height);
            bool isAsleep = false;
            float x = Settings.IsLeft ? rowWidth : width;
            float skyLeft = Settings.IsLeft ? 0 : width - skyWidth;
            List<Usage> usages = CurrentUsages();
            List<Usage> free = Usage.Settle(shown, usages.Where(usage => Settings.IsUsageShown(usage.LeftAt(DateTime.UtcNow))).ToList(), usageWatcher.Login);
            Gear gear = sky.Gear;
            bool isBreakDue = breaks.IsDue && !IsQuiet && Settings.Break.Value != Settings.NoBreak;
            // A mascot that waits for the user goes on waving.
            Status reminder = isBreakDue ? shown.FirstOrDefault(status => status.Mood != Mood.Waiting && !status.IsLetter) : null;

            frame = shown;
            framePosition = position;
            frameScale = scale;
            frameWidth = width;
            frameRight = x;
            bubbles.Clear();
            lastClouds = clouds;
            clouds = new List<Tuple<PointF, string>>();
            stroked = FindStroked(seconds);
            if (shown.Count > 1 || shown[0].Mood != Mood.Idle || shown[0].Agents.Count > 0)
            {
                lastBusy = seconds;
            }
            using (Bitmap picture = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb))
            {
                using (Graphics graphics = Graphics.FromImage(picture))
                {
                    foreach (Status status in shown)
                    {
                        x -= MascotArt.WidthOf(status);
                        isAsleep = DrawSession(graphics, status, new PointF(position.X + x * scale, position.Y), x, scale, seconds, gear, status == reminder);
                        DrawUsage(graphics, status, usages, x, scale, seconds);
                        AddBubble(x + MascotArt.Width / 2f, status.Lift, status.IsLetter || IsQuiet ? "" : status.News);
                        AddBubble(x + MascotArt.Width / 2f, 0, status == reminder ? MascotArt.Describe(breaks.Worked) + " of work. Take a break!" : "");
                    }
                    graphics.ResetTransform();
                    graphics.ScaleTransform(scale, scale);
                    // The cat comes from the open side.
                    graphics.TranslateTransform(Settings.IsLeft ? LeastWidth : width - LeastWidth, 0);
                    graphics.ScaleTransform(Settings.IsLeft ? -1 : 1, 1);
                    CatArt.Draw(graphics, seconds - lastBusy, sky.Season, width - LeastWidth, seconds < strokedUntil);
                    graphics.ResetTransform();
                    graphics.ScaleTransform(scale, scale);
                    if (!sky.IsWanted)
                    {
                        DrawFreeUsages(graphics, free, usages, skyLeft, skyWidth, seconds, 20);
                    }
                    DrawText(graphics);
                }
                Native.Present(Handle, picture, position);
            }
            position.X += Settings.IsLeft ? 0 : (int)((width - skyWidth) * scale);
            sky.ShowFrame(position, (int)Math.Ceiling(skyWidth * scale), scale, seconds, graphics => DrawFreeUsages(graphics, free, usages, skyLeft, skyWidth, seconds, SkyArt.Height));
            timer.Interval = isAsleep && shown.Count == 1 && !sky.IsWanted && usages.Count == 0 ? AsleepFrameMs : AwakeFrameMs;
        }

        // Gets the usages when the user wants to see them
        // Input: none
        // Output: usages
        private List<Usage> CurrentUsages()
        {
            List<Usage> usages = Settings.Usage.Value == "Off" ? new List<Usage>() : usageWatcher.Current(DateTime.UtcNow, sessions.LoginUsedAt, sessions.LoginStoppedAt);

            sessions.NameAccounts(usages);
            return usages;
        }

        // Draws the usage over the head of a mascot, unless it is on its way or waves its flag
        // Input: graphics, status, all usages, place in the picture, scale, time
        // Output: none
        private void DrawUsage(Graphics graphics, Status status, List<Usage> usages, float x, float scale, double seconds)
        {
            PointF place = new PointF(x + UsageArt.OverHead.X, UsageArt.OverHead.Y);

            if (status.Usage == null || status.Coming < 1 || status.Leaving > 0 || status.IsPushed)
            {
                return;
            }
            graphics.ResetTransform();
            graphics.ScaleTransform(scale, scale);
            UsageArt.Draw(graphics, place, status.Usage.LeftAt(DateTime.UtcNow), status.Usage.GloomAt(DateTime.UtcNow), usages.IndexOf(status.Usage), seconds);
            clouds.Add(Tuple.Create(place, status.Usage.Title(DateTime.UtcNow)));
        }

        // Draws the usages of accounts without a mascot in the sky
        // Input: graphics, these usages, all usages, place and width of the sky in the
        // picture, time, height of the graphics above the mascots
        // Output: none
        private void DrawFreeUsages(Graphics graphics, List<Usage> free, List<Usage> usages, float left, float width, double seconds, float above)
        {
            PointF place;

            for (int i = 0; i < free.Count; i++)
            {
                place = UsageArt.InSky(i, free.Count, width, seconds);
                UsageArt.Draw(graphics, sky.IsWanted ? place : new PointF(left + place.X, place.Y - above), free[i].LeftAt(DateTime.UtcNow), free[i].GloomAt(DateTime.UtcNow), usages.IndexOf(free[i]), seconds);
                clouds.Add(Tuple.Create(new PointF(left + place.X, place.Y - above), free[i].Title(DateTime.UtcNow)));
            }
        }

        // Describes the usages for the menu
        // Input: none
        // Output: one text for each account
        public List<string> DescribeUsages()
        {
            return CurrentUsages().Select(usage => usage.Describe(DateTime.UtcNow) + " (" + usage.ReadAt.ToLocalTime().ToString("HH:mm") + ")").ToList();
        }

        // Draws one session: its mascot with the agents on the right
        // Input: graphics, status, place on the screen, place in the picture, scale, time,
        // gear, whether it reminds of a break
        // Output: true when it sleeps
        private bool DrawSession(Graphics graphics, Status status, PointF corner, float x, float scale, double seconds, Gear gear, bool isReminder)
        {
            Pose pose;
            // Two that clap hands must move together.
            double time = status.Clap != 0 ? seconds : seconds + x * 0.01;

            if (status.IsLetter)
            {
                graphics.ResetTransform();
                graphics.ScaleTransform(scale, scale);
                graphics.TranslateTransform(x, 0);
                MascotArt.DrawLetter(graphics, MascotArt.HatFor(status.Look, DateTime.Now), status.Limit != "" && status.Limit != Sessions.LimitOver);
                return false;
            }
            status.IsUrgent &= !IsQuiet;
            pose = habits.Next(status, seconds, DateTime.Now.Hour);
            pose = isReminder ? Pose.Stretch : pose;
            status.Lift = MascotArt.LiftOf(pose, time);
            graphics.ResetTransform();
            graphics.ScaleTransform(scale, scale);
            graphics.TranslateTransform(x, 0);
            graphics.TranslateTransform(MascotArt.Width / 2f, MascotArt.Height);
            TravelArt.Draw(graphics, status.Way, status.Coming, status.Leaving, 0, () => DrawMascot(graphics, status, pose, seconds, time, corner, scale, gear));
            graphics.ResetTransform();
            graphics.ScaleTransform(scale, scale);
            graphics.TranslateTransform(x + MascotArt.Width - MascotArt.AgentsOverlap, 0);
            MascotArt.DrawAgents(graphics, status.Agents, seconds);
            return pose == Pose.Sleep && status.Agents.Count == 0;
        }

        // Tells whether to show the steps of a session: while it works, not while it rests
        // Input: status
        // Output: boolean
        private static bool HasSteps(Status status)
        {
            return status.Steps > 0 && (status.Mood != Mood.Idle || status.RunningAgents > 0);
        }

        // Draws the mascot of a session with everything it shows
        // Input: graphics with the origin at its feet, status, pose, time, time of its own
        // movements, place on the screen, scale, gear
        // Output: none
        private void DrawMascot(Graphics graphics, Status status, Pose pose, double seconds, double time, PointF corner, float scale, Gear gear)
        {
            graphics.TranslateTransform(-MascotArt.Width / 2f, -MascotArt.Height);
            if (status.IsCloud)
            {
                MascotArt.StandOnCloud(graphics);
            }
            if (HasSteps(status))
            {
                MascotArt.DrawSteps(graphics, status.StepsDone, status.Steps, status.Step != "");
                graphics.TranslateTransform(0, -MascotArt.StepsHeight);
            }
            MascotArt.Draw(graphics, pose, time, status.Facing != 0 ? new PointF(status.Facing, 0) : LookAtMouse(corner, scale), MascotArt.HatFor(status.Look, DateTime.Now), gear, Settings.FillOf(status.Context), FaceOf(status, pose));
            if (status.IsTalking)
            {
                MascotArt.DrawChat(graphics, seconds);
            }
            if (status.IsParty && !IsQuiet)
            {
                MascotArt.DrawConfetti(graphics, seconds);
            }
            if (status.Question != "" && status.Mood == Mood.Idle)
            {
                MascotArt.DrawQuestionMark(graphics, seconds);
            }
        }

        // Chooses the face of a session
        // Input: status, pose
        // Output: face
        private Face FaceOf(Status status, Pose pose)
        {
            AgentStatus agent;
            float middle;
            bool isGreeted = clock.Elapsed.TotalSeconds < greetUntil && FindUnderMouse(out agent, out middle) == status && agent == null;

            return Faces.For(status, pose, Settings.FillOf(status.Context) >= MascotArt.HighPile, status.Session == stroked, isGreeted);
        }

        // Finds the mascot that the mouse strokes
        // Input: time
        // Output: its session, null when there is none
        private string FindStroked(double seconds)
        {
            AgentStatus agent;
            float middle;
            Status status = FindUnderMouse(out agent, out middle);
            string session = status == null || agent != null ? null : status.Session;

            return stroking.Follow(session, Cursor.Position.X / frameScale, seconds) ? session : null;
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

        // Remembers what a mascot says in this frame
        // Input: its middle, height of its jump, text or empty
        // Output: none
        private void AddBubble(float middle, float lift, string text)
        {
            if (text != "")
            {
                bubbles.Add(Tuple.Create(middle, lift, text));
            }
        }

        // Draws a greeting after a click, facts about the mascot under the mouse, or
        // in turn what the mascots say on their own; in a meeting only until when it lasts
        // Input: graphics
        // Output: none
        private void DrawText(Graphics graphics)
        {
            AgentStatus agent;
            float middle;
            Status status = FindUnderMouse(out agent, out middle);
            string text;
            float mouseX = (Cursor.Position.X - framePosition.X) / frameScale;
            float mouseY = (Cursor.Position.Y - framePosition.Y) / frameScale;
            Tuple<PointF, string> cloud = lastClouds.FirstOrDefault(item => Math.Abs(item.Item1.X - mouseX) <= UsageArt.HalfWidth && Math.Abs(item.Item1.Y - mouseY) <= UsageArt.HalfHeight);

            if (IsMeetingOn)
            {
                if (status != null)
                {
                    MascotArt.DrawBubble(graphics, DescribeMeeting(), middle, frameWidth, agent == null ? status.Lift : 0);
                }
                return;
            }
            if (status == null)
            {
                if (cloud != null)
                {
                    MascotArt.DrawBubble(graphics, cloud.Item2, cloud.Item1.X, frameWidth, 0);
                }
                else if (clock.Elapsed.TotalSeconds < noticeUntil)
                {
                    MascotArt.DrawBubble(graphics, notice, frameRight - MascotArt.Width / 2f, frameWidth, 0);
                }
                else if (bubbles.Count > 0)
                {
                    Tuple<float, float, string> bubble = bubbles[(int)(clock.Elapsed.TotalSeconds / BubbleSeconds) % bubbles.Count];

                    MascotArt.DrawBubble(graphics, bubble.Item3, bubble.Item1, frameWidth, bubble.Item2);
                }
                return;
            }
            text = clock.Elapsed.TotalSeconds < greetUntil ? "Hi!" : Describe(status, agent);
            if (text != "")
            {
                MascotArt.DrawBubble(graphics, text, middle, frameWidth, agent == null ? status.Lift : 0);
            }
        }

        // Finds the mascot under the mouse in the last frame
        // Input: none
        // Output: its session or null, its agent or null, and its middle in the picture
        private Status FindUnderMouse(out AgentStatus agent, out float middle)
        {
            float x = (Cursor.Position.X - framePosition.X) / frameScale;
            float y = (Cursor.Position.Y - framePosition.Y) / frameScale;
            float left = frameRight;
            float right;
            int place;
            List<AgentStatus> agents;

            agent = null;
            middle = 0;
            if (y < MascotArt.Height / 2 || y >= MascotArt.Height)
            {
                return null;
            }
            foreach (Status status in frame)
            {
                right = left;
                left -= MascotArt.WidthOf(status);
                if (x < left || x >= right)
                {
                    continue;
                }
                middle = left + (status.IsLetter ? MascotArt.LetterWidth : MascotArt.Width) / 2f;
                agents = MascotArt.ChooseAgents(status.Agents);
                place = (int)Math.Floor((x - left - MascotArt.Width + MascotArt.AgentsOverlap) / MascotArt.AgentWidth);
                if (place >= 0 && place < agents.Count)
                {
                    agent = agents[place];
                    middle = left + MascotArt.Width - MascotArt.AgentsOverlap + (place + 0.5f) * MascotArt.AgentWidth;
                }
                return status;
            }
            return null;
        }

        // Describes a session or one of its agents in a few words
        // Input: status, agent or null
        // Output: text, empty for the resting mascot
        private string Describe(Status status, AgentStatus agent)
        {
            string text = status.Name;

            if (agent != null)
            {
                return (agent.Name == "" ? "agent" : agent.Name) + (agent.IsDone ? ", done in " : ", ") + MascotArt.Describe(agent.Time);
            }
            if (text == "")
            {
                return "";
            }
            if (status.Limit != "")
            {
                return text + ", " + status.Limit;
            }
            if (status.IsLetter)
            {
                return text + ", not seen yet";
            }
            if (status.Question != "")
            {
                return text + ": " + status.Question;
            }
            if (HasSteps(status))
            {
                text += ", " + status.StepsDone + "/" + status.Steps + (status.Step == "" ? "" : ": " + status.Step);
            }
            if (status.RunningAgents > 0)
            {
                text += ", " + status.RunningAgents + (status.RunningAgents == 1 ? " agent" : " agents");
            }
            return text + ", " + (status.BackgroundTasks.Count > 0 ? BackgroundTask.Describe(status.BackgroundTasks, DateTime.UtcNow) : MascotArt.Describe(status.Time)) + (status.IsStuck ? ", stuck?" : "") + (Settings.FillOf(status.Context) > 0 ? ", memory " + (int)(100 * Settings.FillOf(status.Context)) + "%" : "");
        }

        // Gets the scale of the screen
        // Input: none
        // Output: 1 for 100%
        private float GetScale()
        {
            return Native.GetDpiForWindow(Handle) / 96f;
        }

        // Reads a value from the last run
        // Input: file
        // Output: text, empty when there is none
        private static string ReadSaved(string file)
        {
            try
            {
                return File.Exists(file) ? File.ReadAllText(file) : "";
            }
            catch (IOException error)
            {
                Log.Write(error.ToString());
                return "";
            }
        }

        // Remembers a value for the next run
        // Input: file, text
        // Output: none
        private static void Save(string file, string text)
        {
            try
            {
                Directory.CreateDirectory(Log.Folder);
                File.WriteAllText(file, text);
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
