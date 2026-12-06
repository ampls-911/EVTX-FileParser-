using System;
using System.Collections.Generic;
using System.IO;

namespace FileParser.Core
{
    /// <summary>Remembers a few values between runs, in %LOCALAPPDATA%\FileParser\settings.txt.</summary>
    public static class Settings
    {
        private static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FileParser", "settings.txt");

        public static Dictionary<string, string> Load()
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!File.Exists(FilePath)) return values;
                foreach (var line in File.ReadAllLines(FilePath))
                {
                    var i = line.IndexOf('=');
                    if (i > 0) values[line.Substring(0, i)] = line.Substring(i + 1);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return values;
        }

        public static void Save(Dictionary<string, string> values)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                var lines = new List<string>();
                foreach (var kv in values)
                    if (!string.IsNullOrEmpty(kv.Value)) lines.Add(kv.Key + "=" + kv.Value.Replace("\r", "").Replace("\n", ""));
                File.WriteAllLines(FilePath, lines);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
