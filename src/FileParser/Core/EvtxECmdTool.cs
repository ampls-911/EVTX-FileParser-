using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace FileParser.Core
{
    /// <summary>Finds, downloads, updates and runs EvtxECmd (Eric Zimmerman, MIT license).</summary>
    public static class EvtxECmdTool
    {
        /// <summary>Official .NET Framework 4.7.2 build: runs on Windows 10 and 11 without installing a runtime.</summary>
        public const string DownloadUrl = "https://download.ericzimmermanstools.com/EvtxECmd.zip";

        public const string ExeName = "EvtxECmd.exe";

        private static string AppDirectory => AppDomain.CurrentDomain.BaseDirectory;

        /// <summary>Where a downloaded copy goes: next to FileParser if that folder is writable, else in LocalAppData.</summary>
        public static string InstallDirectory
        {
            get
            {
                var local = Path.Combine(AppDirectory, "EvtxECmd");
                if (IsWritable(AppDirectory)) return local;
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FileParser", "EvtxECmd");
            }
        }

        /// <summary>Looks for EvtxECmd.exe: the saved path, next to FileParser, in LocalAppData, then in PATH.</summary>
        public static string Find(string savedPath)
        {
            var candidates = new List<string>();
            if (!string.IsNullOrWhiteSpace(savedPath)) candidates.Add(savedPath);
            candidates.Add(Path.Combine(AppDirectory, ExeName));
            // The official zip may hold the exe in a subfolder, so look one level down as well
            foreach (var root in new[]
                     {
                         Path.Combine(AppDirectory, "EvtxECmd"),
                         Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FileParser", "EvtxECmd"),
                     })
            {
                candidates.Add(Path.Combine(root, ExeName));
                if (Directory.Exists(root))
                    candidates.AddRange(Directory.GetDirectories(root).Select(d => Path.Combine(d, ExeName)));
            }
            foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
            {
                try { if (dir.Trim().Length > 0) candidates.Add(Path.Combine(dir.Trim(), ExeName)); }
                catch (ArgumentException) { /* invalid PATH entry */ }
            }
            return candidates.FirstOrDefault(File.Exists);
        }

        public static string Version(string exePath)
        {
            try { return FileVersionInfo.GetVersionInfo(exePath).FileVersion; }
            catch { return null; }
        }

        /// <summary>Downloads the official zip and extracts it. Returns the path of EvtxECmd.exe.</summary>
        public static async Task<string> DownloadAsync(Action<string> log, CancellationToken token)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var target = InstallDirectory;
            var zip = Path.Combine(Path.GetTempPath(), "EvtxECmd_" + Guid.NewGuid().ToString("N") + ".zip");
            try
            {
                log("Downloading " + DownloadUrl);
                using (var client = new WebClient())
                using (token.Register(client.CancelAsync))
                {
                    client.Headers.Add("User-Agent", "FileParser (EvtxECmd GUI)");
                    await client.DownloadFileTaskAsync(new Uri(DownloadUrl), zip);
                }

                log("Extracting to " + target);
                Directory.CreateDirectory(target);
                using (var archive = ZipFile.OpenRead(zip))
                {
                    foreach (var entry in archive.Entries)
                    {
                        var destination = Path.GetFullPath(Path.Combine(target, entry.FullName));
                        // Refuse entries that would land outside the target folder ("zip slip")
                        if (!destination.StartsWith(Path.GetFullPath(target) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                            continue;
                        if (string.IsNullOrEmpty(entry.Name))
                        {
                            Directory.CreateDirectory(destination);
                            continue;
                        }
                        Directory.CreateDirectory(Path.GetDirectoryName(destination));
                        entry.ExtractToFile(destination, true);
                    }
                }

                var exe = Directory.EnumerateFiles(target, ExeName, SearchOption.AllDirectories).FirstOrDefault();
                if (exe == null) throw new InvalidOperationException("The download did not contain " + ExeName + ".");
                log("EvtxECmd " + Version(exe) + " ready: " + exe);
                return exe;
            }
            catch (WebException) when (token.IsCancellationRequested)
            {
                throw new OperationCanceledException(token);
            }
            finally
            {
                try { File.Delete(zip); } catch { /* temp file */ }
            }
        }

        /// <summary>
        /// Runs EvtxECmd with the given arguments, sending each output line to <paramref name="onLine"/>.
        /// Returns its exit code (0 = success). Cancelling stops the process.
        /// </summary>
        public static Task<int> RunAsync(string exePath, IList<string> arguments, Action<string> onLine, CancellationToken token)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = exePath,                       // the program itself, never cmd.exe
                Arguments = CommandLine.Join(arguments),  // every argument quoted and escaped
                WorkingDirectory = Path.GetDirectoryName(exePath),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };

            var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
            var done = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            // Finished once three things happened, in any order: stdout closed, stderr closed, process exited.
            // (Calling WaitForExit() from an output callback would deadlock on .NET Framework.)
            int pending = 3;

            void Signal()
            {
                if (Interlocked.Decrement(ref pending) != 0) return;
                done.TrySetResult(process.ExitCode);
                process.Dispose();
            }

            process.OutputDataReceived += (s, e) => { if (e.Data == null) Signal(); else onLine(e.Data); };
            process.ErrorDataReceived += (s, e) => { if (e.Data == null) Signal(); else onLine(e.Data); };
            process.Exited += (s, e) => Signal();

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            token.Register(() =>
            {
                try { if (!process.HasExited) process.Kill(); }
                catch (InvalidOperationException) { /* already exited */ }
                catch (System.ComponentModel.Win32Exception) { /* exiting */ }
                done.TrySetCanceled();
            });

            return done.Task;
        }

        private static bool IsWritable(string directory)
        {
            try
            {
                var probe = Path.Combine(directory, ".write_test_" + Guid.NewGuid().ToString("N"));
                File.WriteAllText(probe, "");
                File.Delete(probe);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
