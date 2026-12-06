using System;
using System.IO;
using FileParser.Core;
using Xunit;

namespace FileParser.Tests
{
    public class OptionsTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "fp-options-" + Guid.NewGuid().ToString("N"));
        private readonly string _file;

        public OptionsTests()
        {
            Directory.CreateDirectory(_dir);
            _file = Path.Combine(_dir, "Security.evtx");
            File.WriteAllText(_file, "");
        }

        public void Dispose() => Directory.Delete(_dir, true);

        private EvtxECmdOptions Valid() => new EvtxECmdOptions { InputPath = _file, OutputDirectory = @"C:\out" };

        [Fact]
        public void File_input_uses_f_and_csv_by_default()
        {
            Assert.Equal(new[] { "-f", _file, "--csv", @"C:\out" }, Valid().BuildArguments());
        }

        [Fact]
        public void Folder_input_uses_d()
        {
            var o = Valid();
            o.InputPath = _dir;
            Assert.Equal("-d", o.BuildArguments()[0]);
        }

        [Fact]
        public void All_options_map_to_evtxecmd_arguments()
        {
            var o = Valid();
            o.OutputName = "case42";
            o.Json = true;
            o.Xml = true;
            o.FullJson = true;
            o.IncludeIds = " 4624, 4625 ,4720 - 4726 ";
            o.StartUtc = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);
            o.EndUtc = new DateTime(2026, 12, 2, 8, 0, 0, DateTimeKind.Utc);
            o.RecoverRecords = o.Deduplicate = o.VolumeShadowCopies = o.Debug = true;
            o.Metrics = o.SaveConsoleLog = false;

            Assert.Equal(new[]
            {
                "-f", _file,
                "--csv", @"C:\out", "--csvf", "case42.csv",
                "--json", @"C:\out", "--jsonf", "case42.json",
                "--xml", @"C:\out", "--xmlf", "case42.xml",
                "--fj",
                "--inc", "4624,4625,4720-4726",
                "--sd", "2026-12-01 08:00:00.0000000",
                "--ed", "2026-12-02 08:00:00.0000000",
                "--rr", "--dedupe", "--vss", "--met", "false", "--co", "false", "--debug",
            }, o.BuildArguments());
        }

        [Fact]
        public void Include_wins_over_exclude()
        {
            var o = Valid();
            o.IncludeIds = "4624";
            o.ExcludeIds = "4625";
            var args = o.BuildArguments();
            Assert.Contains("--inc", args);
            Assert.DoesNotContain("--exc", args);
        }

        [Theory]
        [InlineData("4624,abc")]
        [InlineData("4624;4625")]
        [InlineData("-5")]
        public void Invalid_event_id_lists_are_rejected(string ids)
        {
            var o = Valid();
            o.IncludeIds = ids;
            Assert.NotNull(o.Validate());
        }

        [Fact]
        public void Validation_catches_common_mistakes()
        {
            Assert.NotNull(new EvtxECmdOptions { OutputDirectory = @"C:\out" }.Validate());
            Assert.NotNull(new EvtxECmdOptions { InputPath = @"C:\missing.evtx", OutputDirectory = @"C:\out" }.Validate());

            var noFormat = Valid();
            noFormat.Csv = false;
            Assert.NotNull(noFormat.Validate());

            var reversed = Valid();
            reversed.StartUtc = DateTime.UtcNow;
            reversed.EndUtc = DateTime.UtcNow.AddDays(-1);
            Assert.NotNull(reversed.Validate());

            Assert.Null(Valid().Validate());
        }
    }
}
