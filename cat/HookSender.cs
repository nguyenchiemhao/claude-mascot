using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using FishDesk;

namespace ClaudeCat
{
    // Runs inside a Claude Code hook: passes the event to the cat and ends.
    // It never prints and never fails, so Claude works the same without a cat.
    internal static class HookSender
    {
        private const uint TimeoutMs = 1000;

        // Reads the hook input and sends it to the running cat
        // Input: none, the JSON is on standard input
        // Output: none
        public static void Run()
        {
            IntPtr cat = Native.FindWindow(null, MascotWindow.WindowTitle);
            HookEvent hook;

            if (cat == IntPtr.Zero)
            {
                return;
            }
            try
            {
                using (StreamReader input = new StreamReader(Console.OpenStandardInput(), Encoding.UTF8))
                {
                    hook = HookEvent.FromJson(input.ReadToEnd(), Process.GetCurrentProcess().StartTime.ToUniversalTime().Ticks);
                }
                if (hook != null)
                {
                    Send(cat, hook.ToText());
                }
            }
            catch (Exception error)
            {
                Log.Write(error.ToString());
            }
        }

        // Sends text to another process
        // Input: window, text
        // Output: none
        private static void Send(IntPtr window, string text)
        {
            IntPtr result;
            CatNative.CopyData data = new CatNative.CopyData { Size = text.Length * sizeof(char), Data = Marshal.StringToHGlobalUni(text) };
            IntPtr message = Marshal.AllocHGlobal(Marshal.SizeOf(data));

            try
            {
                Marshal.StructureToPtr(data, message, false);
                Native.SendMessageTimeout(window, CatNative.WM_COPYDATA, IntPtr.Zero, message, Native.SMTO_NORMAL, TimeoutMs, out result);
            }
            finally
            {
                Marshal.FreeHGlobal(message);
                Marshal.FreeHGlobal(data.Data);
            }
        }
    }
}
