using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace FileParser.Core
{
    /// <summary>
    /// Builds a Windows command line from separate arguments.
    ///
    /// Windows passes a program one string, which the program splits back into arguments
    /// (the CommandLineToArgvW rules). Every argument is quoted and escaped here, and the
    /// program is started directly, never through cmd.exe: characters such as &amp; | ^ &lt; &gt;
    /// in a file name stay plain text. (Version 1 built a cmd.exe command from file names,
    /// which let a crafted file name run other commands.)
    /// </summary>
    public static class CommandLine
    {
        public static string Join(IEnumerable<string> arguments) => string.Join(" ", arguments.Select(Quote));

        public static string Quote(string argument)
        {
            if (argument == null) argument = "";
            if (argument.Length > 0 && argument.IndexOfAny(new[] { ' ', '\t', '\n', '\v', '"' }) < 0)
                return argument;

            var sb = new StringBuilder("\"");
            int backslashes = 0;
            foreach (var c in argument)
            {
                if (c == '\\')
                {
                    backslashes++;
                    continue;
                }
                if (c == '"')
                {
                    // Backslashes before a quote are doubled, and the quote itself is escaped
                    sb.Append('\\', backslashes * 2 + 1).Append('"');
                }
                else
                {
                    sb.Append('\\', backslashes).Append(c);
                }
                backslashes = 0;
            }
            // Backslashes before the closing quote are doubled, so they do not escape it
            sb.Append('\\', backslashes * 2).Append('"');
            return sb.ToString();
        }
    }
}
