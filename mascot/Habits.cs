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
        Beg,
        Scratch,
        ClapLeft,
        ClapRight,
        Bye,
        BumpLeft,
        BumpRight,
        Hello,
        Search,
        Write,
        Think,
        Test,
        Flag,
        Watch,
    }

    // Decides what the mascot does, including how it spends its free time.
    internal class Habits
    {
        private const double SitSeconds = 6;
        private const double GestureSeconds = 3;
        private const double LeastRestSeconds = 60;
        private const double MoreRestSeconds = 40;
        private static readonly Pose[] MorningRests = { Pose.Coffee, Pose.Music };
        private static readonly Pose[] DayRests = { Pose.Beach, Pose.Fish, Pose.Music, Pose.Coffee };
        private static readonly Pose[] EveningRests = { Pose.Music, Pose.Fish, Pose.Sleep };
        private static readonly Pose[] NightRests = { Pose.Sleep };
        // The only rest to take, or Sit to follow the time of day
        public Pose Favourite = Pose.Sit;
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
            if (IsResting())
            {
                activity = Pose.Stretch;
                nextChange = seconds + GestureSeconds;
            }
        }

        // Chooses the pose for this moment
        // Input: status of the session, time in seconds, hour of the day
        // Output: pose
        public Pose Next(Status status, double seconds, int hour)
        {
            bool isFree = status.Mood == Mood.Idle || status.Mood == Mood.Working;

            if (status.IsGreeting)
            {
                activity = Pose.Sit;
                nextChange = seconds + SitSeconds;
                return Pose.Hello;
            }
            if (status.Mood != Mood.Idle || status.Agents.Count > 0)
            {
                activity = Pose.Sit;
                nextChange = seconds + SitSeconds;
                if (isFree && status.IsStuck)
                {
                    return Pose.Scratch;
                }
                if (isFree && status.IsPushed)
                {
                    return Pose.Flag;
                }
                if (status.Clap != 0 && status.Mood == Mood.Working)
                {
                    return status.Clap < 0 ? Pose.BumpLeft : Pose.BumpRight;
                }
                if (status.Clap != 0)
                {
                    return status.Clap < 0 ? Pose.ClapLeft : Pose.ClapRight;
                }
                if (status.IsUrgent)
                {
                    return Pose.Beg;
                }
                return isFree && status.RunningAgents > 0 ? Pose.Direct : status.Mood == Mood.Working ? PoseFor(status.Work) : PoseFor(status.Mood);
            }
            if (status.Leisure != Leisure.None)
            {
                activity = Pose.Sit;
                nextChange = seconds + SitSeconds;
                return status.Leisure == Leisure.Bye ? Pose.Bye : Pose.Coffee;
            }
            if (seconds >= nextChange)
            {
                ChangeActivity(seconds, Favourite == Pose.Sit ? RestsAt(hour) : new[] { Favourite });
            }
            return activity;
        }

        // Goes from one rest to the next, with a short gesture between them
        // Input: time in seconds, rests that suit the hour
        // Output: none
        private void ChangeActivity(double seconds, Pose[] rests)
        {
            Pose[] others = rests.Length > 1 ? rests.Where(rest => rest != lastRest).ToArray() : rests;
            bool isFirst = lastRest == Pose.Sit;

            // Nobody wakes up only to go on sleeping.
            if (IsResting() && !(activity == Pose.Sleep && rests.Length == 1 && rests[0] == Pose.Sleep))
            {
                activity = random.Next(2) == 0 ? Pose.Stretch : Pose.Scuttle;
                nextChange = seconds + GestureSeconds;
                return;
            }
            activity = lastRest = isFirst && rests == MorningRests ? Pose.Coffee : others[random.Next(others.Length)];
            nextChange = seconds + LeastRestSeconds + random.NextDouble() * MoreRestSeconds;
        }

        // Tells whether the mascot is in the middle of a rest
        // Input: none
        // Output: boolean
        private bool IsResting()
        {
            return activity != Pose.Sit && activity != Pose.Stretch && activity != Pose.Scuttle;
        }

        // Lists the rests that suit the time of day
        // Input: hour, 0 to 23
        // Output: rests
        private static Pose[] RestsAt(int hour)
        {
            if (hour >= 22 || hour < 5)
            {
                return NightRests;
            }
            if (hour < 11)
            {
                return MorningRests;
            }
            return hour < 18 ? DayRests : EveningRests;
        }

        // Matches a pose to the work of a session
        // Input: work
        // Output: pose
        private static Pose PoseFor(Work work)
        {
            switch (work)
            {
                case Work.Think:
                    return Pose.Think;
                case Work.Search:
                    return Pose.Search;
                case Work.Write:
                    return Pose.Write;
                case Work.Test:
                    return Pose.Test;
                case Work.Watch:
                    return Pose.Watch;
                default:
                    return Pose.Type;
            }
        }

        // Matches a pose to what has happened to Claude
        // Input: mood
        // Output: pose
        private static Pose PoseFor(Mood mood)
        {
            switch (mood)
            {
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
