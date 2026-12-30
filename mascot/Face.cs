using System;
using System.Collections.Generic;

namespace ClaudeMascot
{
    // What a face shows
    internal enum Face
    {
        Calm,
        Focused,
        Curious,
        Asking,
        Glad,
        Thrilled,
        Worried,
        Crying,
        Tired,
        Sleepy,
        Loving,
        Cheeky,
    }

    // Chooses the face that suits what a mascot goes through.
    internal static class Faces
    {
        // Chooses the face of a session
        // Input: status, pose, whether its memory is nearly full, whether the mouse strokes
        // it, whether it says hi after a click
        // Output: face
        public static Face For(Status status, Pose pose, bool isFull, bool isStroked, bool isGreeted)
        {
            if (isStroked)
            {
                return Face.Loving;
            }
            if (isGreeted)
            {
                return Face.Cheeky;
            }
            switch (pose)
            {
                case Pose.Stretch:
                case Pose.Sleep:
                    return Face.Sleepy;
                case Pose.Flag:
                    return Face.Thrilled;
                case Pose.Scratch:
                    return Face.Curious;
                case Pose.Music:
                case Pose.Bye:
                case Pose.ClapLeft:
                case Pose.ClapRight:
                case Pose.BumpLeft:
                case Pose.BumpRight:
                    return Face.Glad;
            }
            switch (status.Mood)
            {
                case Mood.Waiting:
                    return Face.Asking;
                case Mood.Done:
                    return status.IsParty ? Face.Thrilled : Face.Glad;
                case Mood.Failed:
                    return status.Limit != "" ? Face.Crying : Face.Worried;
                case Mood.Working:
                    return isFull ? Face.Tired : pose == Pose.Direct ? Face.Focused : For(status.Work);
                default:
                    return pose == Pose.Direct ? Face.Focused : Face.Calm;
            }
        }

        // Chooses the face of an agent
        // Input: work
        // Output: face
        public static Face For(Work work)
        {
            switch (work)
            {
                case Work.Think:
                case Work.Search:
                    return Face.Curious;
                case Work.Rest:
                case Work.Watch:
                    return Face.Calm;
                case Work.Bye:
                    return Face.Glad;
                default:
                    return Face.Focused;
            }
        }
    }

    // Notices that the mouse strokes a mascot: it goes to and fro over it, without a click.
    internal class Stroking
    {
        private const double EnjoySeconds = 3;
        private const double TurnsSeconds = 2;
        private const int EnoughTurns = 3;
        private const float LeastWay = 10;
        private readonly Queue<double> turns = new Queue<double>();
        private string stroked;
        private float edge;
        private int direction;
        private double lovedUntil;

        // Follows the mouse
        // Input: id of the mascot under it or null, its place, time in seconds
        // Output: whether the mascot feels stroked
        public bool Follow(string session, float x, double seconds)
        {
            if (session != stroked)
            {
                stroked = session;
                edge = x;
                direction = 0;
                lovedUntil = 0;
                turns.Clear();
            }
            if (session == null)
            {
                return false;
            }
            if ((x - edge) * direction > 0)
            {
                edge = x;
            }
            else if (Math.Abs(x - edge) >= LeastWay)
            {
                if (direction != 0)
                {
                    turns.Enqueue(seconds);
                }
                direction = Math.Sign(x - edge);
                edge = x;
            }
            while (turns.Count > 0 && seconds - turns.Peek() > TurnsSeconds)
            {
                turns.Dequeue();
            }
            if (turns.Count >= EnoughTurns)
            {
                lovedUntil = seconds + EnjoySeconds;
            }
            return seconds < lovedUntil;
        }
    }
}
