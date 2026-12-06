using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Linq;
using System.Threading;

namespace FileParser.Core
{
    public sealed class ConversionOptions
    {
        public string InputPath { get; set; }
        public string OutputDirectory { get; set; }
        public OutputFormat Format { get; set; } = OutputFormat.Csv;
        public bool Recursive { get; set; }
        public bool Merge { get; set; }
        public bool RenderMessages { get; set; }
        public EventFilter Filter { get; set; } = new EventFilter();
    }

    public sealed class ConversionResult
    {
        public int FilesConverted { get; set; }
        public int FilesFailed { get; set; }
        public long Events { get; set; }
        public List<string> Outputs { get; } = new List<string>();
    }

    public sealed class ProgressInfo
    {
        public int FileIndex { get; set; }
        public int FileCount { get; set; }
        public string Message { get; set; }
    }

    /// <summary>Converts one .evtx file or every .evtx file in a folder.</summary>
    public static class Converter
    {
        public static List<string> FindInputFiles(string inputPath, bool recursive)
        {
            if (File.Exists(inputPath)) return new List<string> { Path.GetFullPath(inputPath) };
            if (Directory.Exists(inputPath))
                return Directory.EnumerateFiles(inputPath, "*.evtx",
                        recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly)
                    .OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
            throw new FileNotFoundException($"Input not found: {inputPath}");
        }

        public static ConversionResult Run(ConversionOptions options, IProgress<ProgressInfo> progress, CancellationToken token)
        {
            var files = FindInputFiles(options.InputPath, options.Recursive);
            if (files.Count == 0) throw new InvalidOperationException("No .evtx file found in the selected folder.");

            Directory.CreateDirectory(options.OutputDirectory);
            var result = new ConversionResult();
            var ext = EventWriters.Extension(options.Format);
            var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void Report(int index, string message) =>
                progress?.Report(new ProgressInfo { FileIndex = index, FileCount = files.Count, Message = message });

            IEventWriter merged = null;
            try
            {
                if (options.Merge)
                {
                    var baseName = Directory.Exists(options.InputPath)
                        ? new DirectoryInfo(options.InputPath).Name + "_merged"
                        : Path.GetFileNameWithoutExtension(options.InputPath);
                    var mergedPath = UniquePath(options.OutputDirectory, baseName, ext, usedNames);
                    merged = EventWriters.Create(options.Format, mergedPath);
                    result.Outputs.Add(mergedPath);
                }

                for (int i = 0; i < files.Count; i++)
                {
                    token.ThrowIfCancellationRequested();
                    var file = files[i];
                    Report(i, $"Reading {Path.GetFileName(file)}");

                    string outPath = null;
                    IEventWriter writer = merged;
                    long count = 0;
                    try
                    {
                        if (writer == null)
                        {
                            outPath = UniquePath(options.OutputDirectory, Path.GetFileNameWithoutExtension(file), ext, usedNames);
                            writer = EventWriters.Create(options.Format, outPath);
                        }

                        foreach (var e in EvtxReader.Read(file, options.Filter, options.RenderMessages, token))
                        {
                            writer.Write(e);
                            count++;
                            if (count % 5000 == 0) Report(i, $"{Path.GetFileName(file)}: {count:N0} events");
                        }

                        if (merged == null)
                        {
                            writer.Dispose();
                            writer = null;
                            result.Outputs.Add(outPath);
                        }

                        result.FilesConverted++;
                        result.Events += count;
                        Report(i + 1, $"{Path.GetFileName(file)}: {count:N0} events");
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception ex) when (ex is EventLogException || ex is UnauthorizedAccessException || ex is IOException)
                    {
                        result.FilesFailed++;
                        Report(i + 1, $"FAILED {Path.GetFileName(file)}: {Explain(ex, file)}");
                        if (merged == null && writer != null)
                        {
                            writer.Dispose();
                            writer = null;
                            TryDelete(outPath);
                        }
                    }
                    finally
                    {
                        if (merged == null && writer != null) writer.Dispose();
                    }
                }
            }
            finally
            {
                merged?.Dispose();
            }

            return result;
        }

        private static string Explain(Exception ex, string file)
        {
            if (ex is UnauthorizedAccessException ||
                file.IndexOf(@"\winevt\Logs\", StringComparison.OrdinalIgnoreCase) >= 0 && ex is EventLogException)
                return "access denied. Live system logs need administrator rights: copy the file first, or run as administrator.";
            return ex.Message.Trim();
        }

        private static string UniquePath(string directory, string baseName, string ext, HashSet<string> used)
        {
            var name = baseName + ext;
            // Two inputs with the same name (from different subfolders) must not overwrite each other
            for (int i = 2; used.Contains(name); i++)
                name = $"{baseName}_{i}{ext}";
            used.Add(name);
            return Path.Combine(directory, name);
        }

        private static void TryDelete(string path)
        {
            try { if (path != null && File.Exists(path)) File.Delete(path); }
            catch { /* best effort */ }
        }
    }
}
