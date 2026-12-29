using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace ClaudeMascot
{
    // One event of a cloud session, as cloud-setup.sh sends it through ntfy.sh.
    internal class CloudNews
    {
        // Number of fields of each version; the first one knew no agents
        private static readonly Dictionary<string, int> Versions = new Dictionary<string, int> { { "1", 6 }, { "2", 8 } };
        private const int LongestName = 60;
        private const long NanosecondsPerTick = 100;
        private static readonly string[] Names = { "UserPromptSubmit", "PreToolUse", "PermissionRequest", "PostToolUse", "PostToolUseFailure", "Stop", "StopFailure", "SubagentStart", "SubagentStop", "SessionEnd" };
        private static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        // Number of the message in the channel, to go on after it
        public string Id;
        public DateTime Time;
        public HookEvent Hook;

        // Reads one line of the channel. Whoever knows its name can write to it, so
        // anything unusual is left out.
        // Input: JSON text
        // Output: news, or null when the line is none
        public static CloudNews FromJson(string line)
        {
            Dictionary<string, object> fields;
            string[] parts;
            long order;
            int count;

            try
            {
                fields = new JavaScriptSerializer().DeserializeObject(line) as Dictionary<string, object>;
            }
            catch (ArgumentException)
            {
                return null;
            }
            catch (InvalidOperationException)
            {
                return null;
            }
            if (fields == null || Read(fields, "event") != "message")
            {
                return null;
            }
            parts = Read(fields, "message").Split('\t');
            if (!Versions.TryGetValue(parts[0], out count) || parts.Length != count || !Names.Contains(parts[2]) || !SessionLink.IsCloudSession(parts[3])
                || !long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out order)
                || (count > 6 && !Regex.IsMatch(parts[5], "^[A-Za-z0-9_-]{0,64}\\z")))
            {
                return null;
            }
            return new CloudNews
            {
                Id = Read(fields, "id"),
                Time = Epoch.AddSeconds(ReadTime(fields)),
                Hook = new HookEvent
                {
                    Order = Epoch.Ticks + order / NanosecondsPerTick,
                    Name = parts[2],
                    Session = parts[3],
                    Tool = Shorten(parts[4]),
                    Folder = Shorten(parts[count - 1]),
                    Agent = count > 6 ? parts[5] : "",
                    AgentType = count > 6 ? Shorten(parts[6]) : "",
                    Host = SessionLink.Cloud,
                    App = Sessions.CloudApp,
                },
            };
        }

        // Reads one text field
        // Input: fields, field name
        // Output: value, empty when missing
        private static string Read(Dictionary<string, object> fields, string name)
        {
            object value;

            fields.TryGetValue(name, out value);
            return value as string ?? "";
        }

        // Reads when the message came
        // Input: fields
        // Output: seconds since 1970, 0 when missing
        private static int ReadTime(Dictionary<string, object> fields)
        {
            object value;

            return fields.TryGetValue("time", out value) && value is int ? (int)value : 0;
        }

        // Keeps a name short enough for a bubble
        // Input: name
        // Output: name
        private static string Shorten(string name)
        {
            return name.Length > LongestName ? name.Substring(0, LongestName) : name;
        }
    }
}
