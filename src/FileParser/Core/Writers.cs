using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;

namespace FileParser.Core
{
    public enum OutputFormat { Csv, Json, JsonLines, Xml }

    public interface IEventWriter : IDisposable
    {
        void Write(EvtxEvent e);
    }

    public static class EventWriters
    {
        public static string Extension(OutputFormat format)
        {
            switch (format)
            {
                case OutputFormat.Csv: return ".csv";
                case OutputFormat.Json: return ".json";
                case OutputFormat.JsonLines: return ".jsonl";
                default: return ".xml";
            }
        }

        public static IEventWriter Create(OutputFormat format, string path)
        {
            switch (format)
            {
                case OutputFormat.Csv: return new CsvEventWriter(path);
                case OutputFormat.Json: return new JsonEventWriter(path, lines: false);
                case OutputFormat.JsonLines: return new JsonEventWriter(path, lines: true);
                default: return new XmlEventWriter(path);
            }
        }

        public static bool TryParseFormat(string text, out OutputFormat format)
        {
            switch ((text ?? "").Trim().ToLowerInvariant())
            {
                case "csv": format = OutputFormat.Csv; return true;
                case "json": format = OutputFormat.Json; return true;
                case "jsonl": case "ndjson": format = OutputFormat.JsonLines; return true;
                case "xml": format = OutputFormat.Xml; return true;
                default: format = OutputFormat.Csv; return false;
            }
        }

        internal static string Time(DateTime? utc) =>
            utc?.ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", CultureInfo.InvariantCulture);
    }

    /// <summary>CSV (RFC 4180), UTF-8 with BOM so Excel shows accents correctly. Event fields go in one column.</summary>
    internal sealed class CsvEventWriter : IEventWriter
    {
        private static readonly string[] Header =
        {
            "TimeCreatedUtc", "EventId", "Level", "Provider", "Channel", "Computer",
            "RecordId", "ProcessId", "ThreadId", "UserSid", "Message", "EventData", "SourceFile",
        };

        private readonly StreamWriter _out;

        public CsvEventWriter(string path)
        {
            _out = new StreamWriter(path, false, new UTF8Encoding(true));
            WriteRow(Header);
        }

        public void Write(EvtxEvent e)
        {
            WriteRow(new[]
            {
                EventWriters.Time(e.TimeCreatedUtc), e.EventId.ToString(CultureInfo.InvariantCulture), e.Level,
                e.Provider, e.Channel, e.Computer,
                e.RecordId?.ToString(CultureInfo.InvariantCulture), e.ProcessId?.ToString(CultureInfo.InvariantCulture),
                e.ThreadId?.ToString(CultureInfo.InvariantCulture), e.UserSid, e.Message,
                string.Join(" | ", e.Data.Select(kv => kv.Key + "=" + kv.Value)), e.SourceFile,
            });
        }

        private void WriteRow(IEnumerable<string> cells)
        {
            _out.Write(string.Join(",", cells.Select(Quote)));
            _out.Write("\r\n");
        }

        private static string Quote(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            var needsQuotes = value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0;
            return needsQuotes ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
        }

        private bool _disposed;

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _out.Dispose();
        }
    }

    /// <summary>JSON array, or JSON Lines (one object per line, the format SIEMs ingest directly).</summary>
    internal sealed class JsonEventWriter : IEventWriter
    {
        private readonly StreamWriter _out;
        private readonly bool _lines;
        private bool _first = true;

        public JsonEventWriter(string path, bool lines)
        {
            _lines = lines;
            _out = new StreamWriter(path, false, new UTF8Encoding(false));
            if (!_lines) _out.Write("[");
        }

        public void Write(EvtxEvent e)
        {
            if (!_lines)
            {
                _out.Write(_first ? "\n  " : ",\n  ");
                _first = false;
            }

            var sb = new StringBuilder("{");
            Field(sb, "TimeCreatedUtc", EventWriters.Time(e.TimeCreatedUtc));
            Number(sb, "EventId", e.EventId);
            Field(sb, "Level", e.Level);
            Field(sb, "Provider", e.Provider);
            Field(sb, "Channel", e.Channel);
            Field(sb, "Computer", e.Computer);
            Number(sb, "RecordId", e.RecordId);
            Number(sb, "ProcessId", e.ProcessId);
            Number(sb, "ThreadId", e.ThreadId);
            Field(sb, "UserSid", e.UserSid);
            if (e.Message != null) Field(sb, "Message", e.Message);
            sb.Append("\"EventData\":{");
            sb.Append(string.Join(",", e.Data.Select(kv => Escape(kv.Key) + ":" + Escape(kv.Value))));
            sb.Append("},");
            Field(sb, "SourceFile", e.SourceFile, last: true);
            sb.Append("}");

            _out.Write(sb.ToString());
            if (_lines) _out.Write("\n");
        }

        private static void Field(StringBuilder sb, string name, string value, bool last = false)
        {
            sb.Append(Escape(name)).Append(':').Append(value == null ? "null" : Escape(value));
            if (!last) sb.Append(',');
        }

        private static void Number(StringBuilder sb, string name, long? value)
        {
            sb.Append(Escape(name)).Append(':')
              .Append(value?.ToString(CultureInfo.InvariantCulture) ?? "null").Append(',');
        }

        internal static string Escape(string s)
        {
            var sb = new StringBuilder(s.Length + 2).Append('"');
            foreach (var c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            return sb.Append('"').ToString();
        }

        private bool _disposed;

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (!_lines) _out.Write(_first ? "]\n" : "\n]\n");
            _out.Dispose();
        }
    }

    /// <summary>XML: the original event XML, wrapped in an &lt;Events&gt; root.</summary>
    internal sealed class XmlEventWriter : IEventWriter
    {
        private readonly XmlWriter _out;

        public XmlEventWriter(string path)
        {
            _out = XmlWriter.Create(path, new XmlWriterSettings { Indent = true, Encoding = new UTF8Encoding(false) });
            _out.WriteStartDocument();
            _out.WriteStartElement("Events");
        }

        public void Write(EvtxEvent e)
        {
            using (var reader = XmlReader.Create(new StringReader(e.RawXml)))
                _out.WriteNode(reader, true);
        }

        private bool _disposed;

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _out.WriteEndElement();
            _out.WriteEndDocument();
            _out.Dispose();
        }
    }
}
