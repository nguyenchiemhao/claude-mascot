using System;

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
    }

    // Decides what the mascot does, including its lazy habits.
    internal class Habits
    {
        private const double NapAfterSeconds = 300;
        private const double GestureSeconds = 3;
        private readonly Random random;
        private double lastActive;
        private double gestureStart;
        private Pose gesture = Pose.Scuttle;
        private bool isAsleep;

        // Creates a mascot that is awake
        // Input: random
        // Output: none
        public Habits(Random random)
        {
            this.random = random;
            gestureStart = 8;
        }

        // Keeps the mascot awake, or wakes it with a stretch
        // Input: time in seconds
        // Output: none
        public void Touch(double seconds)
        {
            lastActive = seconds;
            if (isAsleep)
            {
                isAsleep = false;
                gesture = Pose.Stretch;
                gestureStart = seconds;
            }
        }

        // Chooses the pose for this moment
        // Input: mood, time in seconds
        // Output: pose
        public Pose Next(Mood mood, double seconds)
        {
            if (mood != Mood.Idle)
            {
                isAsleep = false;
                lastActive = seconds;
                gestureStart = seconds + 10;
                return PoseFor(mood);
            }
            if (seconds - lastActive > NapAfterSeconds)
            {
                isAsleep = true;
                return Pose.Sleep;
            }
            if (seconds >= gestureStart + GestureSeconds)
            {
                gesture = random.Next(3) == 0 ? Pose.Stretch : Pose.Scuttle;
                gestureStart = seconds + 12 + random.NextDouble() * 18;
            }
            return seconds >= gestureStart ? gesture : Pose.Sit;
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
                default:
                    return Pose.Shake;
            }
        }
    }
}
