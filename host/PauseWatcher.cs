using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;

namespace FishDesk
{
    // Reports when the tank should pause (full-screen app or locked PC) and when
    // it is only covered by a maximized window.
    internal class PauseWatcher : IDisposable
    {
        private readonly Timer timer = new Timer { Interval = 1000 };
        private bool locked;
        private bool paused;
        private bool covered;

        public event Action<bool> Changed;
        public event Action<bool> CoveredChanged;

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

        // Raises the events for states that differ from the last ones
        // Input: none
        // Output: none
        private void Update()
        {
            bool nowPaused = locked || IsFullScreen();
            bool nowCovered = IsCovered();

            if (nowPaused != paused)
            {
                paused = nowPaused;
                if (Changed != null)
                {
                    Changed(paused);
                }
            }
            if (nowCovered != covered)
            {
                covered = nowCovered;
                if (CoveredChanged != null)
                {
                    CoveredChanged(covered);
                }
            }
        }

        // Tells whether a maximized window hides the primary monitor
        // Input: none
        // Output: boolean
        private static bool IsCovered()
        {
            Rectangle screen = Screen.PrimaryScreen.Bounds;
            bool found = false;

            if (Native.IsDesktop(Native.GetForegroundWindow()))
            {
                return false;
            }
            Native.EnumWindows(delegate(IntPtr window, IntPtr data)
            {
                Native.Rect rect;
                int cloaked;

                if (!Native.IsWindowVisible(window) || !Native.IsZoomed(window) || !Native.GetWindowRect(window, out rect))
                {
                    return true;
                }
                // Windows on other virtual desktops are cloaked.
                Native.DwmGetWindowAttribute(window, Native.DWMWA_CLOAKED, out cloaked, sizeof(int));
                found = cloaked == 0 && screen.Contains((rect.Left + rect.Right) / 2, (rect.Top + rect.Bottom) / 2);
                return !found;
            }, IntPtr.Zero);
            return found;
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
