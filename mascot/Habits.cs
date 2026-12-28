using System;
using System.Linq;

namespace ClaudeMascot
{
    internal enum Pose
    {
        Sit,
        Scuttle,
        Stretch,
        Sleep,
        Type,
        Wave,
        Jump,
        Shake,
        Direct,
        Coffee,
        Beach,
        Music,
        Fish,
    }

    // Decides what the mascot does, including how it spends its free time.
    internal class Habits
    {
        private const double SitSeconds = 6;
        private const double GestureSeconds = 3;
        private const double LeastRestSeconds = 60;
        private const double MoreRestSeconds = 40;
        private static readonly Pose[] Rests = { Pose.Coffee, Pose.Beach, Pose.Sleep, Pose.Music, Pose.Fish };
        private readonly Random random;
        private Pose activity = Pose.Sit;
        private Pose lastRest = Pose.Sit;
        private double nextChange = SitSeconds;

        // Creates a mascot that has just sat down
        // Input: random
        // Output: none
        public Habits(Random random)
        {
            this.random = random;
        }

        // Interrupts a rest with a stretch; another rest follows
        // Input: time in seconds
        // Output: none
        public void Touch(double seconds)
        {
            if (Rests.Contains(activity))
            {
                activity = Pose.Stretch;
                nextChange = seconds + GestureSeconds;
            }
        }

        // Chooses the pose for this moment
        // Input: status of the session, time in seconds
        // Output: pose
        public Pose Next(Status status, double seconds)
        {
            bool isFree = status.Mood == Mood.Idle || status.Mood == Mood.Working;

            if (status.Mood != Mood.Idle || status.Agents.Count > 0)
            {
                activity = Pose.Sit;
                nextChange = seconds + SitSeconds;
                return isFree && status.RunningAgents > 0 ? Pose.Direct : PoseFor(status.Mood);
            }
            if (seconds >= nextChange)
            {
                ChangeActivity(seconds);
            }
            return activity;
        }

        // Goes from one rest to the next, with a short gesture between them
        // Input: time in seconds
        // Output: none
        private void ChangeActivity(double seconds)
        {
            Pose[] others = Rests.Where(rest => rest != lastRest).ToArray();

            if (Rests.Contains(activity))
            {
                activity = random.Next(2) == 0 ? Pose.Stretch : Pose.Scuttle;
                nextChange = seconds + GestureSeconds;
                return;
            }
            activity = lastRest = others[random.Next(others.Length)];
            nextChange = seconds + LeastRestSeconds + random.NextDouble() * MoreRestSeconds;
        }

        // Matches a pose to what Claude is doing
        // Input: mood
        // Output: pose
        private static Pose PoseFor(Mood mood)
        {
            switch (mood)
            {
                case Mood.Working:
                    return Pose.Type;
                case Mood.Waiting:
                    return Pose.Wave;
                case Mood.Done:
                    return Pose.Jump;
                case Mood.Failed:
                    return Pose.Shake;
                default:
                    return Pose.Sit;
            }
        }
    }
}
