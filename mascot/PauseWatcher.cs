using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ClaudeMascot
{
    // Reports when a full-screen app is active or the PC is locked.
    internal class PauseWatcher : IDisposable
    {
        private readonly Timer timer = new Timer { Interval = 1000 };
        private bool locked;
        private bool paused;

        public event Action<bool> Changed;

        // Starts watching
        // Input: none
        // Output: none
        public PauseWatcher()
        {
            timer.Tick += delegate { Update(); };
            SystemEvents.SessionSwitch += OnSessionSwitch;
            timer.Start();
        }

        // Stops watching
        // Input: none
        // Output: none
        public void Dispose()
        {
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            timer.Dispose();
        }

        // Remembers whether the PC is locked
        // Input: sender, event
        // Output: none
        private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionLock)
            {
                locked = true;
            }
            else if (e.Reason == SessionSwitchReason.SessionUnlock)
            {
                locked = false;
            }
            Update();
        }

        // Raises the event when the state differs from the last one
        // Input: none
        // Output: none
        private void Update()
        {
            bool nowPaused = locked || IsFullScreen();

            if (nowPaused != paused)
            {
                paused = nowPaused;
                if (Changed != null)
                {
                    Changed(paused);
                }
            }
        }

        // Tells whether the active window fills the primary monitor
        // Input: none
        // Output: boolean
        private static bool IsFullScreen()
        {
            IntPtr window = Native.GetForegroundWindow();
            Native.Rect rect;

            if (window == IntPtr.Zero || Native.IsDesktop(window) || !Native.GetWindowRect(window, out rect))
            {
                return false;
            }
            if ((Native.GetWindowLong(window, Native.GWL_EXSTYLE) & Native.WS_EX_TRANSPARENT) != 0)
            {
                // Click-through overlays, such as a screen recorder's frame, hide nothing.
                return false;
            }
            return Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom).Contains(Screen.PrimaryScreen.Bounds);
        }
    }
}
