using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using FileParser.Core;

namespace FileParser
{
    /// <summary>Main window. Built in code (no designer file) so the layout is easy to read and review.</summary>
    internal sealed class MainForm : Form
    {
        private readonly TextBox _input = new TextBox { Dock = DockStyle.Fill };
        private readonly TextBox _output = new TextBox { Dock = DockStyle.Fill };
        private readonly ComboBox _format = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
        private readonly CheckBox _recursive = new CheckBox { Text = "Include subfolders", AutoSize = true };
        private readonly CheckBox _merge = new CheckBox { Text = "Merge into one file", AutoSize = true };
        private readonly CheckBox _messages = new CheckBox { Text = "Render messages (slower)", AutoSize = true };
        private readonly TextBox _ids = new TextBox { Dock = DockStyle.Fill };
        private readonly CheckBox _useFrom = new CheckBox { Text = "From", AutoSize = true };
        private readonly CheckBox _useTo = new CheckBox { Text = "To", AutoSize = true };
        private readonly DateTimePicker _from = NewDatePicker();
        private readonly DateTimePicker _to = NewDatePicker();
        private readonly CheckBox[] _levels =
        {
            new CheckBox { Text = "Critical", AutoSize = true, Tag = 1 },
            new CheckBox { Text = "Error", AutoSize = true, Tag = 2 },
            new CheckBox { Text = "Warning", AutoSize = true, Tag = 3 },
            new CheckBox { Text = "Information", AutoSize = true, Tag = 4 },
            new CheckBox { Text = "Verbose", AutoSize = true, Tag = 5 },
        };
        private readonly Button _convert = new Button { Text = "Convert", Width = 110, Height = 32 };
        private readonly Button _cancel = new Button { Text = "Cancel", Width = 90, Height = 32, Enabled = false };
        private readonly Button _openOutput = new Button { Text = "Open output folder", Width = 150, Height = 32, Enabled = false };
        private readonly ProgressBar _progress = new ProgressBar { Dock = DockStyle.Fill, Height = 18 };
        private readonly TextBox _log = new TextBox
        {
            Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
            Font = new Font(FontFamily.GenericMonospace, 9f), BackColor = SystemColors.Window,
        };

        private CancellationTokenSource _cts;

        public MainForm()
        {
            Text = "FileParser - EVTX converter";
            Font = new Font("Segoe UI", 9f);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(760, 640);
            MinimumSize = new Size(640, 560);
            StartPosition = FormStartPosition.CenterScreen;
            AllowDrop = true;

            _format.Items.AddRange(new object[] { "CSV", "JSON", "JSON Lines (SIEM)", "XML" });
            _format.SelectedIndex = 0;

            Controls.Add(BuildLayout());

            DragEnter += (s, e) => e.Effect = DroppedPath(e) != null ? DragDropEffects.Copy : DragDropEffects.None;
            DragDrop += (s, e) => SetInput(DroppedPath(e));
            _convert.Click += async (s, e) => await ConvertAsync();
            _cancel.Click += (s, e) => _cts?.Cancel();
            _openOutput.Click += (s, e) => OpenFolder(_output.Text);
            FormClosing += (s, e) => _cts?.Cancel();

            Log("Drop an .evtx file or a folder on this window, or use the Browse buttons.");
        }

        private Control BuildLayout()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = 6,
            };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            // Input and output
            var files = Group("Files");
            var filesGrid = Grid(4);
            var browseFile = new Button { Text = "File...", AutoSize = true };
            var browseFolder = new Button { Text = "Folder...", AutoSize = true };
            var browseOutput = new Button { Text = "Browse...", AutoSize = true };
            browseFile.Click += (s, e) => BrowseFile();
            browseFolder.Click += (s, e) => BrowseFolder(_input, true);
            browseOutput.Click += (s, e) => BrowseFolder(_output, false);
            filesGrid.Controls.Add(MakeLabel("Input (.evtx file or folder)"), 0, 0);
            filesGrid.Controls.Add(_input, 1, 0);
            filesGrid.Controls.Add(browseFile, 2, 0);
            filesGrid.Controls.Add(browseFolder, 3, 0);
            filesGrid.Controls.Add(MakeLabel("Output folder"), 0, 1);
            filesGrid.Controls.Add(_output, 1, 1);
            filesGrid.Controls.Add(browseOutput, 2, 1);
            filesGrid.SetColumnSpan(browseOutput, 2);
            files.Controls.Add(filesGrid);

            // Output options
            var options = Group("Output");
            var optionsRow = Flow();
            optionsRow.Controls.Add(MakeLabel("Format"));
            optionsRow.Controls.Add(_format);
            optionsRow.Controls.Add(_recursive);
            optionsRow.Controls.Add(_merge);
            optionsRow.Controls.Add(_messages);
            options.Controls.Add(optionsRow);

            // Filters
            var filters = Group("Filters (optional)");
            var filtersGrid = Grid(2);
            filtersGrid.Controls.Add(MakeLabel("Event IDs"), 0, 0);
            var idsPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true };
            idsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            idsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            idsPanel.Controls.Add(_ids, 0, 0);
            idsPanel.Controls.Add(new Label { Text = "e.g. 4624, 4625, 4720-4726", AutoSize = true, ForeColor = SystemColors.GrayText, Anchor = AnchorStyles.Left }, 1, 0);
            filtersGrid.Controls.Add(idsPanel, 1, 0);
            filtersGrid.Controls.Add(MakeLabel("Time range"), 0, 1);
            var timeRow = Flow();
            timeRow.Controls.AddRange(new Control[] { _useFrom, _from, _useTo, _to });
            filtersGrid.Controls.Add(timeRow, 1, 1);
            filtersGrid.Controls.Add(MakeLabel("Levels"), 0, 2);
            var levelRow = Flow();
            levelRow.Controls.AddRange(_levels.Cast<Control>().ToArray());
            levelRow.Controls.Add(new Label { Text = "(none checked = all)", AutoSize = true, ForeColor = SystemColors.GrayText, Margin = new Padding(6, 6, 0, 0) });
            filtersGrid.Controls.Add(levelRow, 1, 2);
            filters.Controls.Add(filtersGrid);

            _useFrom.CheckedChanged += (s, e) => _from.Enabled = _useFrom.Checked;
            _useTo.CheckedChanged += (s, e) => _to.Enabled = _useTo.Checked;
            _from.Enabled = _to.Enabled = false;
            _from.Value = DateTime.Now.Date.AddDays(-7);
            _to.Value = DateTime.Now;

            // Actions
            var actions = Flow();
            actions.Controls.AddRange(new Control[] { _convert, _cancel, _openOutput });
            var progressRow = new Panel { Dock = DockStyle.Top, Height = 26, Padding = new Padding(0, 4, 0, 4) };
            progressRow.Controls.Add(_progress);

            root.Controls.Add(files, 0, 0);
            root.Controls.Add(options, 0, 1);
            root.Controls.Add(filters, 0, 2);
            root.Controls.Add(actions, 0, 3);
            root.Controls.Add(progressRow, 0, 4);
            root.Controls.Add(_log, 0, 5);
            return root;
        }

        // ---- Actions -----------------------------------------------------------------------

        private async Task ConvertAsync()
        {
            ConversionOptions options;
            try
            {
                options = ReadOptions();
            }
            catch (Exception ex) when (ex is FormatException || ex is ArgumentException)
            {
                MessageBox.Show(this, ex.Message, "Check the settings", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SetRunning(true);
            _log.Clear();
            Log($"Converting to {options.Format} in {options.OutputDirectory}");
            Log($"Query: {options.Filter.ToXPath()}");

            _cts = new CancellationTokenSource();
            var progress = new Progress<ProgressInfo>(p =>
            {
                _progress.Maximum = Math.Max(1, p.FileCount);
                _progress.Value = Math.Min(p.FileIndex, _progress.Maximum);
                Log(p.Message);
            });

            try
            {
                var token = _cts.Token;
                var result = await Task.Run(() => Converter.Run(options, progress, token));
                Log("");
                Log($"Done: {result.Events:N0} events from {result.FilesConverted} file(s), {result.FilesFailed} failed.");
                foreach (var output in result.Outputs) Log("  -> " + output);
                _openOutput.Enabled = true;
            }
            catch (OperationCanceledException)
            {
                Log("Cancelled. Files written so far are incomplete.");
            }
            catch (Exception ex)
            {
                Log("Error: " + ex.Message);
                MessageBox.Show(this, ex.Message, "Conversion failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _cts.Dispose();
                _cts = null;
                SetRunning(false);
            }
        }

        private ConversionOptions ReadOptions()
        {
            var input = _input.Text.Trim().Trim('"');
            if (input.Length == 0) throw new ArgumentException("Choose an .evtx file or a folder first.");
            if (!File.Exists(input) && !Directory.Exists(input)) throw new ArgumentException("The input file or folder does not exist.");

            var output = _output.Text.Trim().Trim('"');
            if (output.Length == 0) throw new ArgumentException("Choose an output folder.");

            var options = new ConversionOptions
            {
                InputPath = input,
                OutputDirectory = output,
                Format = (OutputFormat)_format.SelectedIndex,
                Recursive = _recursive.Checked,
                Merge = _merge.Checked,
                RenderMessages = _messages.Checked,
            };
            options.Filter.ParseEventIds(_ids.Text);
            if (_useFrom.Checked) options.Filter.FromUtc = _from.Value.ToUniversalTime();
            if (_useTo.Checked) options.Filter.ToUtc = _to.Value.ToUniversalTime();
            if (options.Filter.FromUtc > options.Filter.ToUtc) throw new ArgumentException("The start of the time range is after its end.");
            foreach (var level in _levels.Where(c => c.Checked)) options.Filter.Levels.Add((int)level.Tag);
            return options;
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
            using (var dialog = new OpenFileDialog { Filter = "Event log files (*.evtx)|*.evtx|All files (*.*)|*.*", Title = "Choose an event log" })
                if (dialog.ShowDialog(this) == DialogResult.OK) SetInput(dialog.FileName);
        }

        private void BrowseFolder(TextBox target, bool isInput)
        {
            using (var dialog = new FolderBrowserDialog { Description = isInput ? "Folder containing .evtx files" : "Output folder" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                if (isInput) SetInput(dialog.SelectedPath);
                else target.Text = dialog.SelectedPath;
            }
        }

        private static string DroppedPath(DragEventArgs e)
        {
            if (!(e.Data.GetData(DataFormats.FileDrop) is string[] paths) || paths.Length != 1) return null;
            var path = paths[0];
            if (Directory.Exists(path)) return path;
            return File.Exists(path) && path.EndsWith(".evtx", StringComparison.OrdinalIgnoreCase) ? path : null;
        }

        private void OpenFolder(string path)
        {
            if (Directory.Exists(path)) Process.Start("explorer.exe", "\"" + path + "\"");
        }

        private void SetRunning(bool running)
        {
            _convert.Enabled = !running;
            _cancel.Enabled = running;
            AllowDrop = !running;
            UseWaitCursor = running;
            _cancel.UseWaitCursor = false;
            if (!running) _progress.Value = _progress.Maximum;
            else _progress.Value = 0;
        }

        private void Log(string line) => _log.AppendText(line + Environment.NewLine);

        // ---- Layout helpers ----------------------------------------------------------------

        private static GroupBox Group(string title) =>
            new GroupBox { Text = title, Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(8) };

        private static TableLayoutPanel Grid(int columns)
        {
            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = columns };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 2; i < columns; i++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            return grid;
        }

        private static FlowLayoutPanel Flow() =>
            new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };

        private static Label MakeLabel(string text) =>
            new Label { Text = text, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 7, 8, 3) };

        private static DateTimePicker NewDatePicker() =>
            new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd HH:mm", Width = 150 };
    }
}
