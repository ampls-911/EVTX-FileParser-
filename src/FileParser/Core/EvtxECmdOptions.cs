using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace FileParser.Core
{
    /// <summary>The settings chosen in the window, turned into EvtxECmd arguments.</summary>
    public sealed class EvtxECmdOptions
    {
        /// <summary>Time format EvtxECmd expects for --sd and --ed (its default --dt).</summary>
        public const string DateFormat = "yyyy-MM-dd HH:mm:ss.fffffff";

        private static readonly Regex IdList = new Regex(@"^\s*\d{1,5}(\s*-\s*\d{1,5})?(\s*,\s*\d{1,5}(\s*-\s*\d{1,5})?)*\s*$");

        public string InputPath { get; set; }
        public string OutputDirectory { get; set; }

        /// <summary>Optional base name for the output files; EvtxECmd's timestamped default name otherwise.</summary>
        public string OutputName { get; set; }

        public bool Csv { get; set; } = true;
        public bool Json { get; set; }
        public bool Xml { get; set; }
        public bool FullJson { get; set; }

        public string IncludeIds { get; set; }
        public string ExcludeIds { get; set; }
        public DateTime? StartUtc { get; set; }
        public DateTime? EndUtc { get; set; }

        public bool RecoverRecords { get; set; }
        public bool Deduplicate { get; set; }
        public bool VolumeShadowCopies { get; set; }
        public bool Metrics { get; set; } = true;
        public bool SaveConsoleLog { get; set; } = true;
        public bool Debug { get; set; }
        public string MapsDirectory { get; set; }

        /// <summary>Checks the settings. Returns null when they are valid, otherwise a message for the user.</summary>
        public string Validate()
        {
            if (string.IsNullOrWhiteSpace(InputPath)) return "Choose an .evtx file or a folder.";
            if (!File.Exists(InputPath) && !Directory.Exists(InputPath)) return "The input file or folder does not exist.";
            if (string.IsNullOrWhiteSpace(OutputDirectory)) return "Choose an output folder.";
            if (!Csv && !Json && !Xml) return "Choose at least one output format.";
            if (!string.IsNullOrWhiteSpace(IncludeIds) && !IdList.IsMatch(IncludeIds))
                return "Event IDs to include: use numbers and ranges, e.g. 4624,4625,4720-4726";
            if (!string.IsNullOrWhiteSpace(ExcludeIds) && !IdList.IsMatch(ExcludeIds))
                return "Event IDs to exclude: use numbers and ranges, e.g. 4624,4625,4720-4726";
            if (StartUtc != null && EndUtc != null && StartUtc > EndUtc) return "The start date is after the end date.";
            if (!string.IsNullOrWhiteSpace(OutputName) && OutputName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                return "The output file name contains characters that are not allowed in file names.";
            return null;
        }

        /// <summary>The EvtxECmd arguments, one per item, not quoted (CommandLine.Join quotes them).</summary>
        public List<string> BuildArguments()
        {
            var args = new List<string>();
            args.Add(Directory.Exists(InputPath) ? "-d" : "-f");
            args.Add(InputPath);

            var name = string.IsNullOrWhiteSpace(OutputName) ? null : Path.GetFileNameWithoutExtension(OutputName.Trim());
            if (Csv) AddOutput(args, "csv", name, ".csv");
            if (Json) AddOutput(args, "json", name, ".json");
            if (Xml) AddOutput(args, "xml", name, ".xml");
            if (Json && FullJson) args.Add("--fj");

            if (!string.IsNullOrWhiteSpace(IncludeIds)) { args.Add("--inc"); args.Add(Compact(IncludeIds)); }
            else if (!string.IsNullOrWhiteSpace(ExcludeIds)) { args.Add("--exc"); args.Add(Compact(ExcludeIds)); }
            if (StartUtc != null) { args.Add("--sd"); args.Add(FormatDate(StartUtc.Value)); }
            if (EndUtc != null) { args.Add("--ed"); args.Add(FormatDate(EndUtc.Value)); }

            if (RecoverRecords) args.Add("--rr");
            if (Deduplicate) args.Add("--dedupe");
            if (VolumeShadowCopies) args.Add("--vss");
            if (!Metrics) { args.Add("--met"); args.Add("false"); }
            if (!SaveConsoleLog) { args.Add("--co"); args.Add("false"); }
            if (Debug) args.Add("--debug");
            if (!string.IsNullOrWhiteSpace(MapsDirectory)) { args.Add("--maps"); args.Add(MapsDirectory); }
            return args;
        }

        private void AddOutput(List<string> args, string kind, string name, string extension)
        {
            args.Add("--" + kind);
            args.Add(OutputDirectory);
            if (name != null)
            {
                args.Add("--" + kind + "f");
                args.Add(name + extension);
            }
        }

        private static string Compact(string ids) => Regex.Replace(ids, @"\s+", "");

        public static string FormatDate(DateTime utc) =>
            utc.ToString(DateFormat, CultureInfo.InvariantCulture);
    }
}
