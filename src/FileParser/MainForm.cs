using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using FileParser.Core;

namespace FileParser
{
    /// <summary>
    /// Main window: a graphical front end for EvtxECmd. Built in code (no designer file),
    /// so the whole layout can be read in one place.
    /// </summary>
    internal sealed class MainForm : Form
    {
        // Files
        private readonly TextBox _input = new TextBox { Dock = DockStyle.Fill };
        private readonly TextBox _output = new TextBox { Dock = DockStyle.Fill };
        private readonly TextBox _outputName = new TextBox { Dock = DockStyle.Fill };

        // Formats
        private readonly CheckBox _csv = Check("CSV", true);
        private readonly CheckBox _json = Check("JSON", false);
        private readonly CheckBox _xml = Check("XML", false);
        private readonly CheckBox _fullJson = Check("Full JSON (all event data)", false);

        // Filters
        private readonly TextBox _include = new TextBox { Dock = DockStyle.Fill };
        private readonly TextBox _exclude = new TextBox { Dock = DockStyle.Fill };
        private readonly CheckBox _useStart = Check("From", false);
        private readonly CheckBox _useEnd = Check("To", false);
        private readonly DateTimePicker _start = DatePicker();
        private readonly DateTimePicker _end = DatePicker();

        // Processing options
        private readonly CheckBox _recover = Check("Recover deleted records (--rr)", false);
        private readonly CheckBox _dedupe = Check("Deduplicate (--dedupe)", false);
        private readonly CheckBox _vss = Check("Volume Shadow Copies (--vss, admin)", false);
        private readonly CheckBox _metrics = Check("Show metrics", true);
        private readonly CheckBox _consoleLog = Check("Save console log", true);
        private readonly CheckBox _debug = Check("Debug output", false);

        // EvtxECmd
        private readonly Label _toolStatus = new Label { AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 8, 3) };
        private readonly Button _download = new Button { Text = "Download / update EvtxECmd", AutoSize = true };
        private readonly Button _syncMaps = new Button { Text = "Update maps", AutoSize = true };
        private readonly Button _chooseTool = new Button { Text = "Choose EvtxECmd.exe...", AutoSize = true };
        private readonly ToolTip _toolTip = new ToolTip();

        // Actions
        private readonly Button _run = new Button { Text = "Parse", Width = 110, Height = 32 };
        private readonly Button _cancel = new Button { Text = "Cancel", Width = 90, Height = 32, Enabled = false };
        private readonly Button _copyCommand = new Button { Text = "Copy command", Width = 120, Height = 32 };
        private readonly Button _openOutput = new Button { Text = "Open output folder", Width = 150, Height = 32 };
        private readonly ProgressBar _progress = new ProgressBar { Dock = DockStyle.Fill, Style = ProgressBarStyle.Continuous };
        private readonly TextBox _log = new TextBox
        {
            Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = false,
            Font = new Font("Consolas", 9f), BackColor = Color.FromArgb(30, 30, 30), ForeColor = Color.Gainsboro,
        };

        private readonly Dictionary<string, string> _settings = Settings.Load();
        private string _toolPath;
        private CancellationTokenSource _cts;

        public MainForm()
        {
            Text = "FileParser - EvtxECmd GUI";
            Font = new Font("Segoe UI", 9f);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(820, 760);
            MinimumSize = new Size(800, 640);
            StartPosition = FormStartPosition.CenterScreen;
            AllowDrop = true;

            Controls.Add(BuildLayout());

            DragEnter += (s, e) => e.Effect = DroppedPath(e) != null ? DragDropEffects.Copy : DragDropEffects.None;
            DragDrop += (s, e) => SetInput(DroppedPath(e));
            _run.Click += async (s, e) => await ParseAsync();
            _cancel.Click += (s, e) => _cts?.Cancel();
            _copyCommand.Click += (s, e) => CopyCommand();
            _openOutput.Click += (s, e) => OpenFolder(_output.Text.Trim());
            _download.Click += async (s, e) => await DownloadToolAsync();
            _syncMaps.Click += async (s, e) => await SyncMapsAsync();
            _chooseTool.Click += (s, e) => ChooseTool();
            _useStart.CheckedChanged += (s, e) => _start.Enabled = _useStart.Checked;
            _useEnd.CheckedChanged += (s, e) => _end.Enabled = _useEnd.Checked;
            _json.CheckedChanged += (s, e) => _fullJson.Enabled = _json.Checked;
            _include.TextChanged += (s, e) => _exclude.Enabled = _include.Text.Trim().Length == 0;
            FormClosing += (s, e) => { _cts?.Cancel(); SaveSettings(); };

            _start.Enabled = _end.Enabled = _fullJson.Enabled = false;
            _start.Value = DateTime.Now.Date.AddDays(-7);
            _end.Value = DateTime.Now;
            if (_settings.TryGetValue("output", out var lastOutput)) _output.Text = lastOutput;

            _settings.TryGetValue("evtxecmd", out var savedTool);
            SetTool(EvtxECmdTool.Find(savedTool));

            Log("FileParser: a graphical interface for EvtxECmd by Eric Zimmerman.");
            Log("Drop an .evtx file or a folder of logs on this window, choose the options, then click Parse.");
            if (_toolPath == null)
                Log("EvtxECmd was not found. Click 'Download / update EvtxECmd' (official download) or 'Choose EvtxECmd.exe...'.");
        }

        private Control BuildLayout()
        {
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1 };
            for (int i = 0; i < 6; i++) root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            // 1. Files
            var files = Grid(4);
            var browseFile = new Button { Text = "File...", AutoSize = true };
            var browseFolder = new Button { Text = "Folder...", AutoSize = true };
            var browseOutput = new Button { Text = "Browse...", AutoSize = true };
            var nameHint = Hint("optional, default: timestamped");
            browseFile.Click += (s, e) => BrowseFile();
            browseFolder.Click += (s, e) => BrowseFolder(true);
            browseOutput.Click += (s, e) => BrowseFolder(false);
            files.Controls.Add(MakeLabel("Input (.evtx file or folder)"), 0, 0);
            files.Controls.Add(_input, 1, 0);
            files.Controls.Add(browseFile, 2, 0);
            files.Controls.Add(browseFolder, 3, 0);
            files.Controls.Add(MakeLabel("Output folder"), 0, 1);
            files.Controls.Add(_output, 1, 1);
            files.Controls.Add(browseOutput, 2, 1);
            files.Controls.Add(MakeLabel("Output file name"), 0, 2);
            files.Controls.Add(_outputName, 1, 2);
            files.Controls.Add(nameHint, 2, 2);
            files.SetColumnSpan(nameHint, 2);

            // 2. Formats and processing options
            var formatGrid = Grid(2);
            formatGrid.Controls.Add(MakeLabel("Formats"), 0, 0);
            formatGrid.Controls.Add(Flow(_csv, _json, _xml, _fullJson), 1, 0);
            formatGrid.Controls.Add(MakeLabel("Processing"), 0, 1);
            formatGrid.Controls.Add(Flow(_recover, _dedupe, _vss), 1, 1);
            formatGrid.Controls.Add(MakeLabel("Output"), 0, 2);
            formatGrid.Controls.Add(Flow(_metrics, _consoleLog, _debug), 1, 2);

            // 3. Filters
            var filters = Grid(3);
            var timeRow = Flow(_useStart, _start, _useEnd, _end, Hint("your local time"));
            filters.Controls.Add(MakeLabel("Include event IDs"), 0, 0);
            filters.Controls.Add(_include, 1, 0);
            filters.Controls.Add(Hint("e.g. 4624,4625,4720-4726"), 2, 0);
            filters.Controls.Add(MakeLabel("Exclude event IDs"), 0, 1);
            filters.Controls.Add(_exclude, 1, 1);
            filters.Controls.Add(Hint("ignored when Include is set"), 2, 1);
            filters.Controls.Add(MakeLabel("Time range"), 0, 2);
            filters.Controls.Add(timeRow, 1, 2);
            filters.SetColumnSpan(timeRow, 2);

            // 4. EvtxECmd, 5. actions and progress
            var progressRow = new Panel { Dock = DockStyle.Top, Height = 24, Padding = new Padding(3, 4, 3, 4) };
            progressRow.Controls.Add(_progress);

            root.Controls.Add(Group("Files", files), 0, 0);
            root.Controls.Add(Group("Output and processing", formatGrid), 0, 1);
            root.Controls.Add(Group("Filters (optional)", filters), 0, 2);
            root.Controls.Add(Group("EvtxECmd", Flow(_toolStatus, _download, _syncMaps, _chooseTool)), 0, 3);
            root.Controls.Add(Flow(_run, _cancel, _copyCommand, _openOutput), 0, 4);
            root.Controls.Add(progressRow, 0, 5);
            root.Controls.Add(_log, 0, 6);
            return root;
        }

        // ---- Running EvtxECmd -------------------------------------------------------------------

        private EvtxECmdOptions ReadOptions() => new EvtxECmdOptions
        {
            InputPath = _input.Text.Trim().Trim('"'),
            OutputDirectory = _output.Text.Trim().Trim('"'),
            OutputName = _outputName.Text.Trim(),
            Csv = _csv.Checked,
            Json = _json.Checked,
            Xml = _xml.Checked,
            FullJson = _fullJson.Checked,
            IncludeIds = _include.Text,
            ExcludeIds = _include.Text.Trim().Length == 0 ? _exclude.Text : null,
            StartUtc = _useStart.Checked ? _start.Value.ToUniversalTime() : (DateTime?)null,
            EndUtc = _useEnd.Checked ? _end.Value.ToUniversalTime() : (DateTime?)null,
            RecoverRecords = _recover.Checked,
            Deduplicate = _dedupe.Checked,
            VolumeShadowCopies = _vss.Checked,
            Metrics = _metrics.Checked,
            SaveConsoleLog = _consoleLog.Checked,
            Debug = _debug.Checked,
        };

        private async Task ParseAsync()
        {
            if (_toolPath == null)
            {
                if (MessageBox.Show(this, "EvtxECmd is needed to parse event logs. Download it now from Eric Zimmerman's official site?",
                        "EvtxECmd not found", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                await DownloadToolAsync();
                if (_toolPath == null) return;
            }

            var options = ReadOptions();
            var problem = options.Validate();
            if (problem != null)
            {
                MessageBox.Show(this, problem, "Check the settings", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (NeedsAdmin(options) && !IsAdministrator())
            {
                var answer = MessageBox.Show(this,
                    "Volume Shadow Copies and logs in use (C:\\Windows\\System32\\winevt\\Logs) need administrator rights.\n\nRestart FileParser as administrator?",
                    "Administrator rights needed", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
                if (answer == DialogResult.Yes) { RestartAsAdministrator(); return; }
                if (answer == DialogResult.Cancel) return;
            }

            try
            {
                Directory.CreateDirectory(options.OutputDirectory);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show(this, "Cannot create the output folder: " + ex.Message, "Output folder", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var arguments = options.BuildArguments();
            _log.Clear();
            Log("> " + CommandLine.Quote(_toolPath) + " " + CommandLine.Join(arguments));
            Log("");
            await RunToolAsync(arguments, "Parsing finished.");
        }

        private async Task SyncMapsAsync()
        {
            if (_toolPath == null) { Log("Download EvtxECmd first."); return; }
            Log("");
            Log("Updating maps from github.com/EricZimmerman/evtx ...");
            await RunToolAsync(new List<string> { "--sync" }, "Maps updated.");
        }

        private async Task RunToolAsync(List<string> arguments, string successMessage)
        {
            SetRunning(true);
            _cts = new CancellationTokenSource();
            var started = DateTime.Now;
            try
            {
                var code = await EvtxECmdTool.RunAsync(_toolPath, arguments, LogFromAnyThread, _cts.Token);
                await Task.Delay(150); // let the last output lines reach the log
                Log("");
                Log(code == 0
                    ? $"{successMessage} ({(DateTime.Now - started).TotalSeconds:0.0} s)"
                    : $"EvtxECmd reported an error (exit code {code}). See the messages above.");
            }
            catch (OperationCanceledException)
            {
                Log("");
                Log("Cancelled. Output files may be incomplete.");
            }
            catch (Exception ex)
            {
                Log("Could not run EvtxECmd: " + ex.Message);
            }
            finally
            {
                _cts.Dispose();
                _cts = null;
                SetRunning(false);
            }
        }

        private async Task DownloadToolAsync()
        {
            SetRunning(true);
            _cts = new CancellationTokenSource();
            try
            {
                var exe = await EvtxECmdTool.DownloadAsync(line => Log(line), _cts.Token);
                SetTool(exe);
            }
            catch (OperationCanceledException)
            {
                Log("Download cancelled.");
            }
            catch (Exception ex)
            {
                Log("Download failed: " + ex.Message);
                MessageBox.Show(this, "Download failed: " + ex.Message + "\n\nYou can download EvtxECmd manually from " +
                                      EvtxECmdTool.DownloadUrl + ", unzip it, and use 'Choose EvtxECmd.exe...'.",
                    "Download failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _cts.Dispose();
                _cts = null;
                SetRunning(false);
            }
        }

        private void CopyCommand()
        {
            var options = ReadOptions();
            var problem = options.Validate();
            if (problem != null) { Log("Cannot build the command yet: " + problem); return; }
            var command = CommandLine.Quote(_toolPath ?? EvtxECmdTool.ExeName) + " " + CommandLine.Join(options.BuildArguments());
            Clipboard.SetText(command);
            Log("Copied to clipboard: " + command);
        }

        // ---- Helpers ----------------------------------------------------------------------------

        private void SetTool(string path)
        {
            _toolPath = path;
            if (path == null)
            {
                _toolStatus.Text = "EvtxECmd: not found";
                _toolStatus.ForeColor = Color.Firebrick;
            }
            else
            {
                _toolStatus.Text = "EvtxECmd " + (EvtxECmdTool.Version(path) ?? "");
                _toolStatus.ForeColor = Color.ForestGreen;
                _toolTip.SetToolTip(_toolStatus, path);
                _settings["evtxecmd"] = path;
            }
            _syncMaps.Enabled = path != null && _cts == null;
        }

        private void SetInput(string path)
        {
            if (path == null) return;
            _input.Text = path;
            if (_output.Text.Trim().Length == 0)
            {
                var folder = Directory.Exists(path) ? path : Path.GetDirectoryName(path);
                _output.Text = Path.Combine(folder ?? "", "FileParser-output");
            }
            Log("Input: " + path);
        }

        private void BrowseFile()
        {
            using (var dialog = new OpenFileDialog { Filter = "Event logs (*.evtx)|*.evtx|All files (*.*)|*.*", Title = "Choose an event log" })
                if (dialog.ShowDialog(this) == DialogResult.OK) SetInput(dialog.FileName);
        }

        private void BrowseFolder(bool isInput)
        {
            using (var dialog = new FolderBrowserDialog { Description = isInput ? "Folder with .evtx files (subfolders included)" : "Output folder" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                if (isInput) SetInput(dialog.SelectedPath);
                else _output.Text = dialog.SelectedPath;
            }
        }

        private void ChooseTool()
        {
            using (var dialog = new OpenFileDialog { Filter = "EvtxECmd.exe|EvtxECmd.exe", Title = "Locate EvtxECmd.exe" })
                if (dialog.ShowDialog(this) == DialogResult.OK) SetTool(dialog.FileName);
        }

        private static string DroppedPath(DragEventArgs e)
        {
            if (!(e.Data.GetData(DataFormats.FileDrop) is string[] paths) || paths.Length != 1) return null;
            var path = paths[0];
            if (Directory.Exists(path)) return path;
            return File.Exists(path) && path.EndsWith(".evtx", StringComparison.OrdinalIgnoreCase) ? path : null;
        }

        private static bool NeedsAdmin(EvtxECmdOptions o) =>
            o.VolumeShadowCopies || o.InputPath.IndexOf(@"\winevt\Logs", StringComparison.OrdinalIgnoreCase) >= 0;

        private static bool IsAdministrator()
        {
            using (var identity = WindowsIdentity.GetCurrent())
                return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }

        private void RestartAsAdministrator()
        {
            try
            {
                SaveSettings();
                Process.Start(new ProcessStartInfo(Application.ExecutablePath) { UseShellExecute = true, Verb = "runas" });
                Close();
            }
            catch (System.ComponentModel.Win32Exception)
            {
                Log("Administrator rights were not granted.");
            }
        }

        private void OpenFolder(string path)
        {
            if (Directory.Exists(path)) Process.Start("explorer.exe", CommandLine.Quote(path));
            else Log("The output folder does not exist yet.");
        }

        private void SetRunning(bool running)
        {
            _run.Enabled = _download.Enabled = _chooseTool.Enabled = !running;
            _syncMaps.Enabled = !running && _toolPath != null;
            _cancel.Enabled = running;
            AllowDrop = !running;
            _progress.Style = running ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;
            _progress.Value = 0;
        }

        private void SaveSettings()
        {
            _settings["output"] = _output.Text.Trim();
            Settings.Save(_settings);
        }

        private void Log(string line) => _log.AppendText(line + Environment.NewLine);

        /// <summary>EvtxECmd output arrives on a background thread; the log box can only be changed on the UI thread.</summary>
        private void LogFromAnyThread(string line)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke((Action)(() => Log(line))); }
            catch (InvalidOperationException) { /* window closing */ }
        }

        // ---- Layout helpers ---------------------------------------------------------------------

        private static GroupBox Group(string title, Control content)
        {
            var box = new GroupBox { Text = title, Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(8) };
            if (content is FlowLayoutPanel) content.Dock = DockStyle.Fill; // a lone row fills the box, under its title
            box.Controls.Add(content);
            return box;
        }

        private static TableLayoutPanel Grid(int columns)
        {
            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = columns };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 2; i < columns; i++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            return grid;
        }

        private static FlowLayoutPanel Flow(params Control[] controls)
        {
            // No wrapping: inside an auto-sized table, a wrapping row reserves the height of one item per line
            var flow = new FlowLayoutPanel
            {
                Anchor = AnchorStyles.Left | AnchorStyles.Right, AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Margin = new Padding(0),
            };
            flow.Controls.AddRange(controls);
            return flow;
        }

        private static Label MakeLabel(string text) =>
            new Label { Text = text, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 7, 8, 3) };

        private static Label Hint(string text) =>
            new Label { Text = text, AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = SystemColors.GrayText, Margin = new Padding(6, 7, 3, 3) };

        private static CheckBox Check(string text, bool isChecked) =>
            new CheckBox { Text = text, Checked = isChecked, AutoSize = true, Margin = new Padding(3, 5, 12, 3) };

        private static DateTimePicker DatePicker() =>
            new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd HH:mm", Width = 140 };
    }
}
