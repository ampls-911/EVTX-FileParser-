# FileParser

A small Windows tool that converts event logs (`.evtx`) to **CSV, JSON, JSON Lines or XML**, so they can be
opened in a spreadsheet, searched with scripts, or ingested by a SIEM such as Elastic or Splunk.

It reads the logs with the Windows event log API itself: no other tool to install, one `.exe`
that runs on any Windows 10 or 11.

<!-- screenshot -->

## Download

Get `FileParser.zip` from the [latest release](../../releases/latest), unzip it, and run `FileParser.exe`.
It needs .NET Framework 4.8, which is already part of Windows 10 (since 1903) and Windows 11.

Windows may show a SmartScreen warning the first time, because the program is not signed:
click **More info → Run anyway**.

## Features

- **Drag and drop** an `.evtx` file or a whole folder (optionally with subfolders)
- **Four formats:** CSV (opens in Excel), JSON, JSON Lines (one event per line, ready for SIEM ingestion), XML
- **Filters** applied while reading, by:
  - Event ID: `4624, 4625, 4720-4726`
  - time range
  - level: critical, error, warning, information, verbose
- **Merge** every file of a folder into one output
- Optional **message rendering** (the human-readable text Event Viewer shows)
- Each event keeps its full `EventData`: for example `TargetUserName`, `IpAddress` and `LogonType` for a 4624 logon
- A **command-line mode** for scripts

## Command line

```
FileParser.exe -i <file.evtx | folder> -o <output folder> [options]

  -f, --format <csv|json|jsonl|xml>   Output format (default: csv)
  -r, --recursive                     Include subfolders
  -m, --merge                         Write all events to a single file
      --ids <list>                    Event IDs, e.g. 4624,4625,4720-4726
      --levels <list>                 critical,error,warning,info,verbose
      --from <date> / --to <date>     Local date/time, e.g. "2026-12-01 08:00"
      --messages                      Render message text (slower)
```

Example: every failed logon from a copied Security log, as JSON Lines:

```
FileParser.exe -i Security.evtx -o out -f jsonl --ids 4625
```

FileParser is a Windows application, so PowerShell does not wait for it by default. Use
`Start-Process -Wait -NoNewWindow FileParser.exe -ArgumentList ...` in scripts.

## Output fields

`TimeCreatedUtc, EventId, Level, Provider, Channel, Computer, RecordId, ProcessId, ThreadId, UserSid,
Message, EventData, SourceFile`

In CSV, `EventData` is one column (`Name=Value | Name=Value`). In JSON it is an object.
XML keeps each event exactly as Windows returns it.

## Notes

- Live logs in `C:\Windows\System32\winevt\Logs` need administrator rights. Copy the file
  elsewhere first, or run FileParser as administrator.
- Message rendering uses the providers' metadata installed on the machine. For logs from another
  computer, some messages may be empty: the raw fields in `EventData` are always present.

## Build from source

Requires the .NET SDK (any recent version) on Windows:

```
dotnet build src/FileParser/FileParser.csproj -c Release
```

Every push is built and tested by GitHub Actions on a real Windows log
([workflow](.github/workflows/build.yml)); tagged versions are published as releases.

## History

Version 1 (2024) was a Windows Forms front end for Eric Zimmerman's EvtxECmd. Version 2 is a rewrite
that reads the logs natively, adds filters, JSON Lines and a command line, and removes a command
injection: v1 built a `cmd.exe` command line from the file name, so a crafted file name could run
extra commands.

## License

MIT
