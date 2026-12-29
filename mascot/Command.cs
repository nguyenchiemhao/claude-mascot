using System.Text.RegularExpressions;

namespace ClaudeMascot
{
    // Sees in a shell command whether it runs tests or pushes to Git. Only that
    // answer leaves the hook, never the command.
    internal static class Command
    {
        public const string Test = "test";
        public const string Push = "push";
        // Where a command starts: at first, or after another one, with what may stand before it
        private const string Start = @"(?:^|[;&|\n(])\s*(?:\w+=\S*\s+)*(?:(?:npx|bunx|uv\s+run|poetry\s+run|bundle\s+exec|php|python3?\s+-m)\s+)?(?:[^\s;&|]*[\\/])?";
        private static readonly Regex Tests = new Regex(Start + @"(?:(?:npm|pnpm|yarn|bun)\s+(?:run\s+)?test|(?:dotnet|cargo|go|artisan|playwright|mvn|gradlew?|flutter|deno|make)\s+test|pytest|vitest|jest|mocha|phpunit|pest|rspec|ctest)(?![\w.-])", RegexOptions.CultureInvariant);
        private static readonly Regex Pushes = new Regex(Start + @"git(?:\s+-[cC]\s+\S+)*\s+push\b(?![^;&|\n]*--dry-run)", RegexOptions.CultureInvariant);
        // Git writes one line for each branch, such as "1a2b3c4..5d6e7f8  main -> main".
        private static readonly Regex Pushed = new Regex(@"^\s*[+*]?\s*(?:[0-9a-f]+\.{2,3}[0-9a-f]+|\[new (?:branch|tag|reference)\])\s+\S+\s+->\s", RegexOptions.CultureInvariant | RegexOptions.Multiline);

        // Tells what a command is good for
        // Input: command, its output, null before it has run
        // Output: Test, Push once it has worked, or empty for all others
        public static string JobOf(string command, string output)
        {
            if (Tests.IsMatch(command))
            {
                return Test;
            }
            return output != null && Pushes.IsMatch(command) && Pushed.IsMatch(output) ? Push : "";
        }
    }
}
