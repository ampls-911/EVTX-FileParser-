using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using FileParser.Core;
using Xunit;
using Xunit.Abstractions;

namespace FileParser.Tests
{
    /// <summary>
    /// Runs the real EvtxECmd through FileParser's engine on a real event log.
    /// Needs EVTXECMD_PATH and SAMPLE_EVTX (set by the CI workflow); does nothing without them.
    /// </summary>
    public class IntegrationTests
    {
        private readonly ITestOutputHelper _output;
        public IntegrationTests(ITestOutputHelper output) => _output = output;

        [Fact]
        public void Parses_a_real_log_whose_name_contains_shell_characters()
        {
            var exe = Environment.GetEnvironmentVariable("EVTXECMD_PATH");
            var sample = Environment.GetEnvironmentVariable("SAMPLE_EVTX");
            if (string.IsNullOrEmpty(exe) || string.IsNullOrEmpty(sample))
            {
                _output.WriteLine("EVTXECMD_PATH / SAMPLE_EVTX not set: integration test not run.");
                return;
            }

            var dir = Path.Combine(Path.GetTempPath(), "fp-it-" + Guid.NewGuid().ToString("N"));
            var outDir = Path.Combine(dir, "out folder");
            Directory.CreateDirectory(dir);
            // Through cmd.exe (version 1), "& echo" would have started a second command
            var input = Path.Combine(dir, "app log & echo injected ^ (1).evtx");
            File.Copy(sample, input);

            var options = new EvtxECmdOptions
            {
                InputPath = input, OutputDirectory = outDir, OutputName = "result",
                Csv = true, Json = true, IncludeIds = "0-65535",
            };
            Assert.Null(options.Validate());

            var lines = new List<string>();
            var code = EvtxECmdTool.RunAsync(exe, options.BuildArguments(), l => { lock (lines) lines.Add(l); }, CancellationToken.None).Result;
            foreach (var l in lines) _output.WriteLine(l);

            // Exit code 0 and output written: EvtxECmd received the whole name as one file path
            Assert.Equal(0, code);

            var csv = File.ReadAllLines(Path.Combine(outDir, "result.csv"));
            Assert.True(csv.Length > 1, "CSV has no event rows");
            Assert.StartsWith("RecordNumber,", csv[0]);

            var json = File.ReadAllLines(Path.Combine(outDir, "result.json")).Where(l => l.Trim().Length > 0).ToList();
            Assert.NotEmpty(json);
            Assert.All(json, l => Assert.StartsWith("{", l));

            Directory.Delete(dir, true);
        }

        [Fact]
        public void Captures_evtxecmd_output()
        {
            var exe = Environment.GetEnvironmentVariable("EVTXECMD_PATH");
            if (string.IsNullOrEmpty(exe)) return;

            var lines = new List<string>();
            var code = EvtxECmdTool.RunAsync(exe, new[] { "--help" }, l => { lock (lines) lines.Add(l); }, CancellationToken.None).Result;

            Assert.Equal(0, code);
            Assert.Contains(lines, l => l.Contains("--csv"));
        }
    }
}
