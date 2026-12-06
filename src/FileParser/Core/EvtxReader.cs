using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Threading;
using System.Xml.Linq;

namespace FileParser.Core
{
    /// <summary>
    /// Reads .evtx files with the Windows event log API (EventLogReader), so no external tool is needed.
    /// </summary>
    public static class EvtxReader
    {
        private static readonly XNamespace Ns = "http://schemas.microsoft.com/win/2004/08/events/event";

        public static IEnumerable<EvtxEvent> Read(string path, EventFilter filter, bool renderMessage, CancellationToken token)
        {
            var query = new EventLogQuery(path, PathType.FilePath, (filter ?? new EventFilter()).ToXPath());
            using (var reader = new EventLogReader(query))
            {
                while (true)
                {
                    token.ThrowIfCancellationRequested();
                    var record = reader.ReadEvent();
                    if (record == null) yield break;
                    using (record)
                    {
                        yield return Convert(record, path, renderMessage);
                    }
                }
            }
        }

        private static EvtxEvent Convert(EventRecord record, string path, bool renderMessage)
        {
            var e = new EvtxEvent
            {
                SourceFile = path,
                RecordId = record.RecordId,
                TimeCreatedUtc = record.TimeCreated?.ToUniversalTime(),
                EventId = record.Id,
                Level = LevelName(record.Level),
                Provider = record.ProviderName,
                Channel = Safe(() => record.LogName),
                Computer = Safe(() => record.MachineName),
                ProcessId = record.ProcessId,
                ThreadId = record.ThreadId,
                UserSid = record.UserId?.Value,
                RawXml = record.ToXml(),
            };

            if (renderMessage)
                e.Message = Safe(() => record.FormatDescription());

            ExtractData(e);
            return e;
        }

        /// <summary>Reads EventData/Data and UserData fields from the event XML.</summary>
        private static void ExtractData(EvtxEvent e)
        {
            XElement root;
            try { root = XElement.Parse(e.RawXml); }
            catch { return; }

            var eventData = root.Element(Ns + "EventData");
            if (eventData != null)
            {
                int index = 0;
                foreach (var data in eventData.Elements(Ns + "Data"))
                {
                    var name = (string)data.Attribute("Name");
                    Add(e, string.IsNullOrEmpty(name) ? $"Data{index}" : name, data.Value);
                    index++;
                }
            }

            // UserData has a provider-specific structure: keep its leaf elements
            var userData = root.Element(Ns + "UserData");
            if (userData != null)
            {
                foreach (var leaf in userData.Descendants().Where(x => !x.HasElements))
                    Add(e, leaf.Name.LocalName, leaf.Value);
            }
        }

        private static void Add(EvtxEvent e, string name, string value)
        {
            // Keep names unique, so JSON objects stay valid
            var key = name;
            for (int i = 2; e.Data.Any(kv => kv.Key == key); i++) key = $"{name}_{i}";
            e.Data.Add(new KeyValuePair<string, string>(key, value));
        }

        public static string LevelName(byte? level)
        {
            switch (level)
            {
                case 1: return "Critical";
                case 2: return "Error";
                case 3: return "Warning";
                case 0:
                case 4: return "Information";
                case 5: return "Verbose";
                case null: return null;
                default: return level.Value.ToString();
            }
        }

        private static string Safe(Func<string> get)
        {
            // Some properties need the provider's metadata, which may be missing on this machine
            try { return get(); }
            catch (EventLogException) { return null; }
            catch (InvalidOperationException) { return null; }
        }
    }
}
