using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

namespace ClaudeMascot
{
    // Win32 declarations used by the mascot.
    internal static class Native
    {
        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_LAYERED = 0x00080000;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const uint SMTO_NORMAL = 0x0;
        public const int SW_RESTORE = 9;
        public const uint TH32CS_SNAPPROCESS = 0x2;
        public const int WM_COPYDATA = 0x004A;
        public const int WS_EX_TOPMOST = 0x00000008;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const int MA_NOACTIVATE = 3;
        public const int WM_HOTKEY = 0x0312;
        public const uint MOD_ALT = 0x1;
        public const uint MOD_CONTROL = 0x2;
        public const uint MOD_SHIFT = 0x4;
        public const uint MOD_NOREPEAT = 0x4000;
        public const int WM_MOUSEACTIVATE = 0x0021;
        private const int ULW_ALPHA = 2;
        private const int AC_SRC_ALPHA = 1;

        private const uint ES_CONTINUOUS = 0x80000000;
        private const uint ES_SYSTEM_REQUIRED = 0x1;

        public delegate bool EnumWindowsCallback(IntPtr window, IntPtr data);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct ProcessEntry
        {
            public int Size;
            public int Usage;
            public int Id;
            public IntPtr Heap;
            public int Module;
            public int Threads;
            public int Parent;
            public int Priority;
            public int Flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string File;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct LastInput
        {
            public int Size;
            public int Time;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct Point
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct Rect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindow(string className, string title);

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessageTimeout(IntPtr window, uint message, IntPtr wParam, IntPtr lParam, uint flags, uint timeout, out IntPtr result);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);

        [DllImport("user32.dll")]
        public static extern bool UnregisterHotKey(IntPtr window, int id);

        [DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr window, int index);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr window, StringBuilder name, int capacity);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsCallback callback, IntPtr data);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr window);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr window, int command);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr window);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr window, StringBuilder text, int capacity);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr window, out int process);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr CreateToolhelp32Snapshot(uint flags, int process);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "Process32FirstW")]
        public static extern bool Process32First(IntPtr snapshot, ref ProcessEntry entry);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "Process32NextW")]
        public static extern bool Process32Next(IntPtr snapshot, ref ProcessEntry entry);

        [DllImport("kernel32.dll")]
        public static extern bool CloseHandle(IntPtr item);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr window, out Rect rect);

        [DllImport("user32.dll")]
        private static extern bool GetLastInputInfo(ref LastInput input);

        [DllImport("kernel32.dll")]
        private static extern uint SetThreadExecutionState(uint state);

        // Keeps the PC from going to sleep by itself, while the screen may turn off. It
        // lasts as long as the calling thread.
        // Input: whether to keep it awake
        // Output: none
        public static void KeepAwake(bool isAwake)
        {
            SetThreadExecutionState(ES_CONTINUOUS | (isAwake ? ES_SYSTEM_REQUIRED : 0));
        }

        // Tells how long the user has not touched mouse and keyboard
        // Input: none
        // Output: time, zero when Windows does not tell
        public static TimeSpan IdleTime()
        {
            LastInput input = new LastInput { Size = Marshal.SizeOf(typeof(LastInput)) };

            // Both count milliseconds and wrap around after 49 days.
            return GetLastInputInfo(ref input) ? TimeSpan.FromMilliseconds(unchecked((uint)(Environment.TickCount - input.Time))) : TimeSpan.Zero;
        }

        // Reads the class name of a window
        // Input: window handle
        // Output: class name, empty when there is none
        public static string ClassOf(IntPtr window)
        {
            StringBuilder name = new StringBuilder(256);

            GetClassName(window, name, name.Capacity);
            return name.ToString();
        }

        // Tells whether a window is the desktop itself
        // Input: top-level window handle
        // Output: true for the desktop
        public static bool IsDesktop(IntPtr window)
        {
            string name = ClassOf(window);

            return name == "Progman" || name == "WorkerW";
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct CopyData
        {
            public IntPtr Kind;
            public int Size;
            public IntPtr Data;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct Blend
        {
            public byte Operation;
            public byte Flags;
            public byte Alpha;
            public byte Format;
        }

        [DllImport("user32.dll")]
        public static extern uint GetDpiForWindow(IntPtr window);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UpdateLayeredWindow(IntPtr window, IntPtr screen, ref Point position, ref Size size, IntPtr source, ref Point origin, int colorKey, ref Blend blend, int flags);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr context);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr context);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr context, IntPtr item);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr item);

        // Shows a picture as the whole window; clear pixels let clicks through
        // Input: window, picture, position on the screen
        // Output: true when Windows accepted it
        public static bool Present(IntPtr window, Bitmap picture, System.Drawing.Point position)
        {
            IntPtr context = CreateCompatibleDC(IntPtr.Zero);
            IntPtr bitmap = picture.GetHbitmap(Color.FromArgb(0));
            IntPtr previous = SelectObject(context, bitmap);
            Point target = new Point { X = position.X, Y = position.Y };
            Point origin = new Point();
            Size size = picture.Size;
            Blend blend = new Blend { Alpha = 255, Format = AC_SRC_ALPHA };

            try
            {
                return UpdateLayeredWindow(window, IntPtr.Zero, ref target, ref size, context, ref origin, 0, ref blend, ULW_ALPHA);
            }
            finally
            {
                SelectObject(context, previous);
                DeleteObject(bitmap);
                DeleteDC(context);
            }
        }
    }
}
