using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace ClaudeMascot
{
    // Reads from the log of a session how much of its memory is in use.
    internal static class ContextReader
    {
        // Logs can have hundreds of megabytes, but the last answer is near the end.
        private const int TailBytes = 1024 * 1024;

        // Finds the size of the conversation at the last answer of Claude
        // Input: path of the log, which Claude Code may be writing just now
        // Output: tokens, 0 when unknown
        public static int Read(string path)
        {
            // shortcut: Claude Code does not document this file; if its format changes,
            // the paper pile stays away.
            string[] lines;
            int tokens;

            try
            {
                lines = ReadTail(path).Split('\n');
            }
            catch (IOException)
            {
                return 0;
            }
            catch (UnauthorizedAccessException)
            {
                return 0;
            }
            for (int i = lines.Length - 1; i >= 0; i--)
            {
                tokens = TokensIn(lines[i]);
                if (tokens > 0)
                {
                    return tokens;
                }
            }
            return 0;
        }

        // Reads the end of a file
        // Input: path
        // Output: text, which can start in the middle of a line
        private static string ReadTail(string path)
        {
            using (FileStream file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (StreamReader reader = new StreamReader(file, Encoding.UTF8))
            {
                file.Seek(-Math.Min(file.Length, TailBytes), SeekOrigin.End);
                return reader.ReadToEnd();
            }
        }

        // Reads the size of the conversation from one line of the log
        // Input: line
        // Output: tokens, 0 when the line does not tell
        private static int TokensIn(string line)
        {
            Dictionary<string, object> entry;
            Dictionary<string, object> usage;

            // Most lines are long and say nothing about it.
            if (!line.Contains("\"usage\":") && !line.Contains("\"compact_boundary\""))
            {
                return 0;
            }
            try
            {
                entry = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(line) as Dictionary<string, object>;
            }
            catch (ArgumentException)
            {
                return 0;
            }
            catch (InvalidOperationException)
            {
                return 0;
            }
            if (entry == null || true.Equals(HookEvent.ReadPart(entry, "isSidechain")))
            {
                return 0;
            }
            if ("compact_boundary".Equals(HookEvent.ReadPart(entry, "subtype")))
            {
                return Number(HookEvent.ReadPart(entry, "compactMetadata") as Dictionary<string, object>, "postTokens");
            }
            usage = HookEvent.ReadPart(entry, "message") as Dictionary<string, object>;
            usage = usage == null ? null : HookEvent.ReadPart(usage, "usage") as Dictionary<string, object>;
            return Number(usage, "input_tokens") + Number(usage, "cache_read_input_tokens") + Number(usage, "cache_creation_input_tokens");
        }

        // Reads a number
        // Input: fields or null, field name
        // Output: number, 0 when missing
        private static int Number(Dictionary<string, object> fields, string name)
        {
            return fields == null ? 0 : HookEvent.ReadPart(fields, name) as int? ?? 0;
        }
    }
}
