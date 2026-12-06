using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using FileParser.Core;

namespace FileParser
{
    /// <summary>Command-line mode: FileParser.exe -i &lt;file or folder&gt; -o &lt;folder&gt; -f csv|json|jsonl|xml [options]</summary>
    internal static class Cli
    {
        private const string Usage = @"FileParser - convert Windows event logs (.evtx)

Usage:
  FileParser.exe -i <file.evtx | folder> -o <output folder> [options]

Options:
  -f, --format <csv|json|jsonl|xml>   Output format (default: csv)
  -r, --recursive                     Include .evtx files in subfolders
  -m, --merge                         Write all events to a single file
      --ids <list>                    Event IDs to keep, e.g. 4624,4625,4720-4726
      --levels <list>                 critical,error,warning,info,verbose
      --from <date>                   Keep events from this local date/time (e.g. 2026-12-01 08:00)
      --to <date>                     Keep events up to this local date/time
      --messages                      Render the message text (slower)
  -h, --help                          Show this help

Without arguments, FileParser opens its window.
Exit codes: 0 success, 1 some files failed, 2 invalid arguments or no input.

In PowerShell, wait for the result with:
  Start-Process -Wait -NoNewWindow .\FileParser.exe -ArgumentList '-i','Security.evtx','-o','out'";

        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int processId);

        public static int Run(string[] args)
        {
            AttachConsole(-1); // write to the console that started us, if any
            Console.WriteLine();

            ConversionOptions options;
            try
            {
                options = Parse(args);
            }
            catch (Exception ex) when (ex is FormatException || ex is ArgumentException)
            {
                Console.Error.WriteLine("Error: " + ex.Message);
                Console.Error.WriteLine("Run FileParser.exe --help for usage.");
                return 2;
            }

            if (options == null)
            {
                Console.WriteLine(Usage);
                return 0;
            }

            try
            {
                var progress = new SyncProgress(p => Console.WriteLine("  " + p.Message));
                var result = Converter.Run(options, progress, CancellationToken.None);
                Console.WriteLine($"Done: {result.Events:N0} events from {result.FilesConverted} file(s), {result.FilesFailed} failed.");
                foreach (var output in result.Outputs) Console.WriteLine("  -> " + output);
                return result.FilesFailed > 0 ? 1 : 0;
            }
            catch (Exception ex) when (ex is FileNotFoundException || ex is InvalidOperationException)
            {
                Console.Error.WriteLine("Error: " + ex.Message);
                return 2;
            }
        }

        private static ConversionOptions Parse(string[] args)
        {
            var o = new ConversionOptions();
            for (int i = 0; i < args.Length; i++)
            {
                string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"Missing value after {args[i]}.");
                switch (args[i].ToLowerInvariant())
                {
                    case "-h": case "--help": case "/?": return null;
                    case "-i": case "--input": o.InputPath = Next(); break;
                    case "-o": case "--output": o.OutputDirectory = Next(); break;
                    case "-f": case "--format":
                        var f = Next();
                        if (!EventWriters.TryParseFormat(f, out var format)) throw new ArgumentException($"Unknown format '{f}'.");
                        o.Format = format;
                        break;
                    case "-r": case "--recursive": o.Recursive = true; break;
                    case "-m": case "--merge": o.Merge = true; break;
                    case "--messages": o.RenderMessages = true; break;
                    case "--ids": o.Filter.ParseEventIds(Next()); break;
                    case "--levels": o.Filter.ParseLevels(Next()); break;
                    case "--from": o.Filter.FromUtc = ParseDate(Next()); break;
                    case "--to": o.Filter.ToUtc = ParseDate(Next()); break;
                    default: throw new ArgumentException($"Unknown option '{args[i]}'.");
                }
            }

            if (string.IsNullOrWhiteSpace(o.InputPath)) throw new ArgumentException("Missing -i <file or folder>.");
            if (string.IsNullOrWhiteSpace(o.OutputDirectory)) throw new ArgumentException("Missing -o <output folder>.");
            return o;
        }

        private static DateTime ParseDate(string s)
        {
            if (!DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var d))
                throw new FormatException($"Invalid date '{s}'. Example: 2026-12-01 08:00");
            return d.ToUniversalTime();
        }

        /// <summary>Progress&lt;T&gt; posts to a thread pool in a console app; this reports in order instead.</summary>
        private sealed class SyncProgress : IProgress<ProgressInfo>
        {
            private readonly Action<ProgressInfo> _action;
            public SyncProgress(Action<ProgressInfo> action) => _action = action;
            public void Report(ProgressInfo value) => _action(value);
        }
    }
}
