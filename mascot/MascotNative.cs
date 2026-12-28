using System;
using System.Drawing;
using System.Runtime.InteropServices;
using FishDesk;

namespace ClaudeMascot
{
    // Win32 declarations that only the mascot needs.
    internal static class MascotNative
    {
        public const int WM_COPYDATA = 0x004A;
        public const int WS_EX_TOPMOST = 0x00000008;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const int MA_NOACTIVATE = 3;
        public const int WM_MOUSEACTIVATE = 0x0021;
        private const int ULW_ALPHA = 2;
        private const int AC_SRC_ALPHA = 1;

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
        private static extern bool UpdateLayeredWindow(IntPtr window, IntPtr screen, ref Native.Point position, ref Size size, IntPtr source, ref Native.Point origin, int colorKey, ref Blend blend, int flags);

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
        public static bool Present(IntPtr window, Bitmap picture, Point position)
        {
            IntPtr context = CreateCompatibleDC(IntPtr.Zero);
            IntPtr bitmap = picture.GetHbitmap(Color.FromArgb(0));
            IntPtr previous = SelectObject(context, bitmap);
            Native.Point target = new Native.Point { X = position.X, Y = position.Y };
            Native.Point origin = new Native.Point();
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
