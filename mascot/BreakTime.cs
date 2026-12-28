using System;

namespace ClaudeMascot
{
    // Finds out when the user has worked for long without a break.
    internal class BreakTime
    {
        private static readonly TimeSpan Limit = TimeSpan.FromMinutes(90);
        private static readonly TimeSpan Repeat = TimeSpan.FromMinutes(15);
        private static readonly TimeSpan Shown = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan Break = TimeSpan.FromMinutes(5);
        // shortcut: a restart of the mascot starts the count again, save it if that matters.
        private DateTime start;
        private DateTime last;

        // Time at work since the last break
        public TimeSpan Worked { get; private set; }

        // Tells whether to show the reminder now
        public bool IsDue
        {
            get { return Worked >= Limit && (Worked - Limit).Ticks % Repeat.Ticks < Shown.Ticks; }
        }

        // Follows the user; call it at least once a minute
        // Input: time, time since the last use of mouse or keyboard
        // Output: none
        public void Update(DateTime now, TimeSpan idle)
        {
            // No update for so long means that the PC slept.
            if (idle >= Break || now - last >= Break)
            {
                start = now;
            }
            last = now;
            Worked = now - start;
        }
    }
}
