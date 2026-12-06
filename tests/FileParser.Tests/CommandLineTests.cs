using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using FileParser.Core;
using Xunit;

namespace FileParser.Tests
{
    public class CommandLineTests
    {
        [Theory]
        [InlineData("simple", "simple")]
        [InlineData("with space", "\"with space\"")]
        [InlineData("", "\"\"")]
        [InlineData(@"C:\out\", @"C:\out\")]
        [InlineData(@"C:\my out\", "\"C:\\my out\\\\\"")]
        [InlineData("say \"hi\"", "\"say \\\"hi\\\"\"")]
        [InlineData("a&b|c^d<e>f", "a&b|c^d<e>f")]
        public void Quote_follows_windows_rules(string input, string expected)
        {
            Assert.Equal(expected, CommandLine.Quote(input));
        }

        /// <summary>
        /// Splits the built command line back with Windows' own parser (the one programs use)
        /// and checks every argument comes back unchanged, whatever characters it contains.
        /// </summary>
        [Fact]
        public void Join_round_trips_through_the_windows_parser()
        {
            var args = new List<string>
            {
                "-f", @"C:\Logs\log & calc.evtx", "--csv", @"C:\out dir\", "--sd", "2026-12-01 00:00:00.0000000",
                "quote\"inside", @"back\\slash", "", "pipe|caret^amp&", "trailing\\",
            };

            var parsed = ParseWithWindows("program.exe " + CommandLine.Join(args));

            Assert.Equal(args, parsed.GetRange(1, parsed.Count - 1));
        }

        [DllImport("shell32.dll", SetLastError = true)]
        private static extern IntPtr CommandLineToArgvW([MarshalAs(UnmanagedType.LPWStr)] string commandLine, out int count);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr memory);

        private static List<string> ParseWithWindows(string commandLine)
        {
            var argv = CommandLineToArgvW(commandLine, out var count);
            try
            {
                var result = new List<string>();
                for (int i = 0; i < count; i++)
                    result.Add(Marshal.PtrToStringUni(Marshal.ReadIntPtr(argv, i * IntPtr.Size)));
                return result;
            }
            finally
            {
                LocalFree(argv);
            }
        }
    }
}
