using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;

namespace ClaudeMascot
{
    internal static class Program
    {
        // Starts the mascot, or passes on one hook event when called with --hook
        // Input: arguments
        // Output: none
        [STAThread]
        private static void Main(string[] args)
        {
            bool isFirst;
            MascotWindow window;

            if (args.Length > 0 && args[0] == "--hook")
            {
                HookSender.Run();
                return;
            }
            using (new Mutex(true, @"Local\ClaudeMascot", out isFirst))
            {
                if (!isFirst)
                {
                    return;
                }
                Application.ThreadException += (sender, e) => Log.Write(e.Exception.ToString());
                AppDomain.CurrentDomain.UnhandledException += (sender, e) => Log.Write(e.ExceptionObject.ToString());
                Application.EnableVisualStyles();
                window = new MascotWindow();
                Application.Run(window);
            }
            // The mutex is free now, so the new one can start.
            if (window.IsRestarting)
            {
                Process.Start(Application.ExecutablePath);
            }
        }
    }
}
