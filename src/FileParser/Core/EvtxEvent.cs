using System;
using System.Collections.Generic;

namespace FileParser.Core
{
    /// <summary>One event read from an .evtx file, with the fields every output format shares.</summary>
    public sealed class EvtxEvent
    {
        public string SourceFile { get; set; }
        public long? RecordId { get; set; }
        public DateTime? TimeCreatedUtc { get; set; }
        public int EventId { get; set; }
        public string Level { get; set; }
        public string Provider { get; set; }
        public string Channel { get; set; }
        public string Computer { get; set; }
        public int? ProcessId { get; set; }
        public int? ThreadId { get; set; }
        public string UserSid { get; set; }

        /// <summary>Rendered message text. Only filled when message rendering is enabled.</summary>
        public string Message { get; set; }

        /// <summary>Event-specific fields (EventData / UserData), in document order.</summary>
        public List<KeyValuePair<string, string>> Data { get; } = new List<KeyValuePair<string, string>>();

        /// <summary>The event as XML, exactly as Windows returns it. Used by the XML output.</summary>
        public string RawXml { get; set; }
    }
}
