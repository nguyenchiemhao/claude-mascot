using System.Text.RegularExpressions;

namespace ClaudeMascot
{
    // Sees in a shell command whether it runs tests, pushes to Git or starts a server. Only that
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

        // What runs until somebody stops it. The words come from the common tools for the web,
        // for PHP, Python, .NET and Ruby; others need a hint in the description.
        private static readonly Regex Servers = new Regex(Start + @"(?:(?:npm|pnpm|yarn|bun)(?:\s+(?:--prefix|--cwd|--filter|--dir|-C|-F|-w)[\s=]\S+)*\s+(?:run\s+)?(?:dev|start|serve|watch|preview)(?:[:-]\w+)*|(?:next|nuxt|astro)\s+(?:dev|start)|vite(?!\s+(?:build|optimize))|(?:ng|webpack|hugo|jekyll|artisan)\s+serve|artisan\s+(?:queue:(?:work|listen)|horizon|schedule:work|reverb:start)|php\s+-S|http\.server|(?:python3?\s+)?manage\.py\s+runserver|flask\s+run|dotnet\s+(?:watch|run)|cargo\s+watch|rails\s+s(?:erver)?|docker(?:\s+|-)compose\s+up(?![^;&|\n]*\s(?:-d|--detach)\b)|(?:nodemon|uvicorn|gunicorn|http-server|live-server|json-server|webpack-dev-server|ngrok)|stripe\s+listen|tail\s+(?:-\w+\s+)*-\w*[fF])(?![\w.-])|\s--watch(?![\w=-])", RegexOptions.CultureInvariant);
        private static readonly Regex ServerWords = new Regex(@"^(?:re)?(?:start|launch)(?:s|ing)?\b.*\b(?:server|app|site|tool|service|worker|watcher)\b|\bdev server\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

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

        // Tells whether a command runs until somebody stops it, like a server or a watcher
        // Input: command, what Claude says about it
        // Output: boolean
        public static bool IsServer(string command, string description)
        {
            return Servers.IsMatch(command) || ServerWords.IsMatch(description);
        }
    }
}
