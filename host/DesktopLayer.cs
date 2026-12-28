using System;
using System.Drawing;

namespace FishDesk
{
    // Places a window between the desktop background and the desktop icons.
    internal static class DesktopLayer
    {
        private const uint SpawnWorkerMessage = 0x052C;

        // Attaches a window behind the desktop icons
        // Input: window handle, bounds in physical screen pixels
        // Output: true when the window is attached
        public static bool Attach(IntPtr window, Rectangle bounds)
        {
            IntPtr progman = Native.FindWindow("Progman", null);
            IntPtr icons;
            IntPtr worker;
            IntPtr ignored;

            if (progman == IntPtr.Zero)
            {
                return false;
            }

            Native.SendMessageTimeout(progman, SpawnWorkerMessage, new IntPtr(0xD), new IntPtr(1), Native.SMTO_NORMAL, 1000, out ignored);
            icons = Native.FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (icons != IntPtr.Zero)
            {
                // Windows 11 24H2 and later keep the icons inside Progman.
                return AttachTo(window, progman, icons, bounds);
            }

            worker = FindWorkerBehindIcons();
            return worker != IntPtr.Zero && AttachTo(window, worker, IntPtr.Zero, bounds);
        }

        // Finds the empty WorkerW created behind the one that holds the icons
        // Input: none
        // Output: window handle, or zero when it does not exist
        private static IntPtr FindWorkerBehindIcons()
        {
            IntPtr worker = IntPtr.Zero;

            Native.EnumWindows(delegate(IntPtr top, IntPtr data)
            {
                if (Native.FindWindowEx(top, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero)
                {
                    worker = Native.FindWindowEx(IntPtr.Zero, top, "WorkerW", null);
                }
                return true;
            }, IntPtr.Zero);
            return worker;
        }

        // Turns the window into a layered child of the parent and positions it
        // Input: window, parent, sibling to sit below (zero for top), bounds
        // Output: true on success
        private static bool AttachTo(IntPtr window, IntPtr parent, IntPtr after, Rectangle bounds)
        {
            int style = Native.GetWindowLong(window, Native.GWL_STYLE);
            int exStyle = Native.GetWindowLong(window, Native.GWL_EXSTYLE);
            Native.Point origin = new Native.Point { X = bounds.X, Y = bounds.Y };

            Native.SetWindowLong(window, Native.GWL_STYLE, (style & ~Native.WS_POPUP) | Native.WS_CHILD);
            Native.SetWindowLong(window, Native.GWL_EXSTYLE, exStyle | Native.WS_EX_LAYERED);
            Native.SetLayeredWindowAttributes(window, 0, 255, Native.LWA_ALPHA);
            Native.SetParent(window, parent);
            if (Native.GetParent(window) != parent)
            {
                return false;
            }

            Native.MapWindowPoints(IntPtr.Zero, parent, ref origin, 1);
            return Native.SetWindowPos(window, after, origin.X, origin.Y, bounds.Width, bounds.Height, Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
        }
    }
}
