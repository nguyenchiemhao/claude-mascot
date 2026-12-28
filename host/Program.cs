using System;
using System.Threading;
using System.Windows.Forms;

namespace FishDesk
{
    internal static class Program
    {
        // Starts the wallpaper app unless it is already running
        // Input: none
        // Output: none
        [STAThread]
        private static void Main()
        {
            bool isFirst;

            using (new Mutex(true, @"Local\FishDesk", out isFirst))
            {
                if (!isFirst)
                {
                    return;
                }
                Application.ThreadException += (sender, e) => Log.Write(e.Exception.ToString());
                AppDomain.CurrentDomain.UnhandledException += (sender, e) => Log.Write(e.ExceptionObject.ToString());
                Application.EnableVisualStyles();
                using (new ControlWindow())
                {
                    Application.Run();
                }
            }
        }
    }
}
