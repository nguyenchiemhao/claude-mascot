using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ClaudeMascot
{
    // The list of steps that Claude keeps for its work. Several tools can write it, so
    // the hook turns each call into one small text, and the mascot applies it here.
    internal class Steps
    {
        private const char Done = 'x';
        private const char Running = '>';
        private const char Open = ' ';
        private const char Gone = '-';
        private const string NewList = "list";
        private const string NewStep = "add";
        private const string Next = "next";
        private const string Marks = "mark";
        private const string AllDone = "end";
        private const int LongestText = 60;

        // One step of the work
        private class Step
        {
            public string Id;
            public string Text;
            public char State;
        }

        private readonly List<Step> all = new List<Step>();

        // Step that was started last
        private Step current;

        public int Count
        {
            get { return all.Count; }
        }

        public int CountDone
        {
            get { return all.Count(step => step.State == Done); }
        }

        // Text of the step that Claude works on, empty when there is none
        public string Current
        {
            get { return current != null && current.State == Running ? current.Text : ""; }
        }

        // Turns a finished tool call into a change of the list
        // Input: tool, its input, its answer or null
        // Output: lines, empty when the call has nothing to do with steps
        public static string ReadChange(string tool, Dictionary<string, object> input, Dictionary<string, object> answer)
        {
            Dictionary<string, object> task;

            if (tool == "TodoWrite")
            {
                return ListOf(HookEvent.ReadPart(input, "todos"));
            }
            if (tool == "TaskCreate")
            {
                task = answer == null ? null : HookEvent.ReadPart(answer, "task") as Dictionary<string, object>;
                return task == null ? "" : NewStep + "\n" + Clean(HookEvent.Read(task, "id")) + "\n" + Clean(HookEvent.Read(input, "subject"));
            }
            if (tool == "TaskUpdate")
            {
                return HookEvent.Read(input, "status") == "" ? "" : Marks + "\n" + StateOf(HookEvent.Read(input, "status")) + Clean(HookEvent.Read(input, "taskId"));
            }
            if (tool.EndsWith("__wrap_up", StringComparison.Ordinal))
            {
                return AllDone;
            }
            if (!tool.EndsWith("__update_plan", StringComparison.Ordinal))
            {
                return "";
            }
            if (HookEvent.ReadPart(input, "items") != null)
            {
                return ListOf(HookEvent.ReadPart(input, "items"));
            }
            if (true.Equals(HookEvent.ReadPart(input, "advance")))
            {
                return Next;
            }
            return Marks + string.Concat((HookEvent.ReadPart(input, "done") as object[] ?? new object[0]).Select(id => "\n" + Done + TextOf(id)))
                + (HookEvent.ReadPart(input, "start") == null ? "" : "\n" + Running + TextOf(HookEvent.ReadPart(input, "start")));
        }

        // Changes the list
        // Input: what ReadChange wrote
        // Output: none
        public void Apply(string change)
        {
            string[] lines = change.Split('\n');

            switch (lines[0])
            {
                case NewList:
                    all.Clear();
                    current = null;
                    foreach (string line in lines.Skip(1).Where(line => line != ""))
                    {
                        all.Add(new Step { Id = (all.Count + 1).ToString(CultureInfo.InvariantCulture), Text = line.Substring(1) });
                        Mark(all.Last(), line[0]);
                    }
                    break;
                case NewStep:
                    if (lines.Length == 3)
                    {
                        all.Add(new Step { Id = lines[1], Text = lines[2], State = Open });
                    }
                    break;
                case Next:
                    all.Where(step => step.State == Running).ToList().ForEach(step => Mark(step, Done));
                    all.Where(step => step.State == Open).Take(1).ToList().ForEach(step => Mark(step, Running));
                    break;
                case Marks:
                    foreach (string line in lines.Skip(1).Where(line => line != ""))
                    {
                        all.Where(step => step.Id == line.Substring(1)).ToList().ForEach(step => Mark(step, line[0]));
                    }
                    break;
                case AllDone:
                    all.ForEach(step => Mark(step, Done));
                    break;
            }
        }

        // Gives a step a new state
        // Input: step, state
        // Output: none
        private void Mark(Step step, char state)
        {
            step.State = state;
            if (state == Running)
            {
                current = step;
            }
            if (state == Gone)
            {
                all.Remove(step);
            }
        }

        // Writes a whole list
        // Input: items with content and status
        // Output: lines
        private static string ListOf(object items)
        {
            return NewList + string.Concat((items as object[] ?? new object[0]).OfType<Dictionary<string, object>>().Select(item => "\n" + StateOf(HookEvent.Read(item, "status")) + Clean(HookEvent.Read(item, "content"))));
        }

        // Translates the state of a step
        // Input: word of the tool
        // Output: state
        private static char StateOf(string status)
        {
            return status == "completed" ? Done : status == "in_progress" ? Running : status == "deleted" ? Gone : Open;
        }

        // Writes the number of a step
        // Input: number
        // Output: text
        private static string TextOf(object number)
        {
            return Clean(Convert.ToString(number, CultureInfo.InvariantCulture));
        }

        // Makes a text fit in one short line
        // Input: text
        // Output: text
        private static string Clean(string text)
        {
            string line = text.Replace('\r', ' ').Replace('\n', ' ').Trim();

            return line.Length > LongestText ? line.Substring(0, LongestText) + "\u2026" : line;
        }
    }
}
