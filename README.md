# FileParser

**A graphical interface for [EvtxECmd](https://github.com/EricZimmerman/evtx)**, Eric Zimmerman's Windows event
log parser.

EvtxECmd is one of the standard DFIR tools for turning `.evtx` logs into CSV, JSON or XML, but it is
command-line only. FileParser puts its options in a window: drop a log or a folder, tick what you need,
click **Parse**. The command it runs is shown, so you also learn the real EvtxECmd syntax.

![FileParser main window](docs/screenshot.png)

## Download

1. Get `FileParser.zip` from the [latest release](../../releases/latest).
2. Unzip it anywhere and run `FileParser.exe`.

The zip already contains EvtxECmd (the official .NET Framework build, with its event maps), so nothing
else needs to be installed on Windows 10 or 11.

Windows may show a SmartScreen warning the first time, because the program is not signed:
click **More info → Run anyway**.

## What you can do

| In the window | EvtxECmd option |
|---|---|
| Input: one `.evtx` file, or a folder (subfolders included), by drag and drop or Browse | `-f` / `-d` |
| Output as CSV (Excel, Timeline Explorer), JSON (one event per line, for a SIEM) and/or XML | `--csv` `--json` `--xml` |
| Choose the output file name | `--csvf` `--jsonf` `--xmlf` |
| Full JSON, with every field of the event | `--fj` |
| Keep or drop event IDs, with ranges: `4624,4625,4720-4726` | `--inc` / `--exc` |
| Time range, picked in local time and converted to UTC | `--sd` / `--ed` |
| Recover deleted records from free space in the log | `--rr` |
| Read logs from Volume Shadow Copies, and remove duplicates | `--vss` `--dedupe` |
| Update the event maps from GitHub | `--sync` |

Also:

- EvtxECmd's output is streamed live in the window, and a run can be cancelled.
- **Copy command** puts the equivalent command line on the clipboard, for scripts and reports.
- If EvtxECmd is missing, FileParser downloads it from the official site, or you can point it to your own copy.
- Parsing the live logs in `C:\Windows\System32\winevt\Logs`, or using shadow copies, needs administrator
  rights: FileParser offers to restart elevated.

## Example: failed logons

1. Copy `Security.evtx` from the machine you investigate, and drop it on the window.
2. Include event IDs: `4625`. Format: CSV.
3. Parse, then open the CSV in Excel or Timeline Explorer. Thanks to the maps, `PayloadData` columns
   already hold the account name, logon type and source IP.

## How it works

FileParser builds EvtxECmd's argument list from the form and starts `EvtxECmd.exe` **directly**, with every
argument escaped by Windows' own rules, never through `cmd.exe`. A file named `log & del *.evtx` is just a file
name, not a second command.

```
src/FileParser/
  MainForm.cs              the window
  Core/EvtxECmdOptions.cs  form settings → EvtxECmd arguments, and their validation
  Core/CommandLine.cs      Windows argument escaping
  Core/EvtxECmdTool.cs     finds, downloads and runs EvtxECmd
tests/FileParser.Tests/    unit tests, plus a real EvtxECmd run on a Windows log
```

## Build

Needs the .NET SDK (6 or later) on Windows:

```
dotnet build src/FileParser/FileParser.csproj -c Release
dotnet test tests/FileParser.Tests
```

Every push is built and tested on GitHub Actions. Tags `v*` publish a release with the zip.

## History

Version 1 (2024) was my first C# project: a WinForms window that passed paths to EvtxECmd through `cmd.exe`.
Version 2 is a rewrite: every EvtxECmd option, safe process handling, a bundled EvtxECmd, tests and automated
releases.

## Credits and license

- [EvtxECmd](https://github.com/EricZimmerman/evtx) by Eric Zimmerman, MIT license, included in the release
  zip with its license.
- FileParser: MIT license, see [LICENSE](LICENSE).
