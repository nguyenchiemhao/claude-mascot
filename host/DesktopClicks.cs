using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FishDesk
{
    // Reports left clicks on the empty desktop of the primary monitor.
    internal class DesktopClicks
    {
        private const ushort LeftDown = 0x0001;
        private const ushort RightDown = 0x0004;
        private const int ButtonFlagsOffset = 4;
        private const int ListItemRole = 34;
        private static readonly uint HeaderSize = (uint)(8 + 2 * IntPtr.Size);

        public event Action<Point> Clicked;

        // Starts listening to the mouse
        // Input: handle of the window that receives WM_INPUT
        // Output: none
        public DesktopClicks(IntPtr target)
        {
            Native.RawInputDevice mouse = new Native.RawInputDevice { UsagePage = 1, Usage = 2, Flags = Native.RIDEV_INPUTSINK, Target = target };

            if (!Native.RegisterRawInputDevices(new[] { mouse }, 1, (uint)Marshal.SizeOf(mouse)))
            {
                throw new Win32Exception();
            }
        }

        // Handles one WM_INPUT message
        // Input: lParam of the message
        // Output: none
        public void Handle(IntPtr input)
        {
            Native.Point cursor;

            if (!IsPrimaryButtonDown(input) || !Native.GetCursorPos(out cursor))
            {
                return;
            }
            if (Screen.PrimaryScreen.Bounds.Contains(cursor.X, cursor.Y) && IsEmptyDesktop(cursor) && Clicked != null)
            {
                Clicked(new Point(cursor.X, cursor.Y));
            }
        }

        // Tells whether the input is a press of the primary button
        // Input: raw input handle
        // Output: boolean
        private static bool IsPrimaryButtonDown(IntPtr input)
        {
            byte[] data = new byte[64];
            uint size = (uint)data.Length;
            ushort wanted = Native.GetSystemMetrics(Native.SM_SWAPBUTTON) == 0 ? LeftDown : RightDown;
            uint read = Native.GetRawInputData(input, Native.RID_INPUT, data, ref size, HeaderSize);

            if (read == uint.MaxValue || read < HeaderSize + ButtonFlagsOffset + 2)
            {
                return false;
            }
            return (BitConverter.ToUInt16(data, (int)HeaderSize + ButtonFlagsOffset) & wanted) != 0;
        }

        // Tells whether a point is on the desktop but not on an icon
        // Input: point in physical screen pixels
        // Output: boolean
        private static bool IsEmptyDesktop(Native.Point point)
        {
            IntPtr window = Native.WindowFromPoint(point);
            string name = Native.ClassOf(window);
            bool isIconLayer = name == "SysListView32" || name == "SHELLDLL_DefView";

            return isIconLayer && Native.IsDesktop(Native.GetAncestor(window, Native.GA_ROOT)) && !IsIcon(point);
        }

        // Tells whether a point is on a desktop icon
        // Input: point in physical screen pixels
        // Output: boolean; true when unsure, so no food is dropped by mistake
        private static bool IsIcon(Native.Point point)
        {
            Accessibility.IAccessible item;
            object child;
            object role;

            try
            {
                if (Native.AccessibleObjectFromPoint(point, out item, out child) != 0)
                {
                    return true;
                }
                role = item.get_accRole(child);
                return role is int && (int)role == ListItemRole;
            }
            catch (COMException error)
            {
                Log.Write("Could not check for an icon: " + error.Message);
                return true;
            }
        }
    }
}
