using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace FileParser.Core
{
    /// <summary>
    /// Filters applied while reading. They are translated into an XPath query, so Windows
    /// skips non-matching events itself instead of the app reading and discarding them.
    /// </summary>
    public sealed class EventFilter
    {
        public List<(int From, int To)> EventIdRanges { get; } = new List<(int, int)>();
        public DateTime? FromUtc { get; set; }
        public DateTime? ToUtc { get; set; }

        /// <summary>Levels to keep (1 = Critical, 2 = Error, 3 = Warning, 4 = Information, 5 = Verbose). Empty = all.</summary>
        public HashSet<int> Levels { get; } = new HashSet<int>();

        public static readonly IReadOnlyDictionary<string, int> LevelNames =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                ["critical"] = 1, ["error"] = 2, ["warning"] = 3, ["information"] = 4, ["info"] = 4, ["verbose"] = 5,
            };

        public bool IsEmpty => EventIdRanges.Count == 0 && FromUtc == null && ToUtc == null && Levels.Count == 0;

        /// <summary>Parses "4624, 4625, 4720-4726". Throws FormatException on invalid input.</summary>
        public void ParseEventIds(string text)
        {
            EventIdRanges.Clear();
            if (string.IsNullOrWhiteSpace(text)) return;
            foreach (var raw in text.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var part = raw.Trim();
                var dash = part.IndexOf('-');
                if (dash > 0)
                {
                    int a = ParseId(part.Substring(0, dash)), b = ParseId(part.Substring(dash + 1));
                    if (a > b) (a, b) = (b, a);
                    EventIdRanges.Add((a, b));
                }
                else
                {
                    int id = ParseId(part);
                    EventIdRanges.Add((id, id));
                }
            }
        }

        private static int ParseId(string s)
        {
            if (!int.TryParse(s.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id > 65535)
                throw new FormatException($"'{s.Trim()}' is not a valid event ID (0-65535).");
            return id;
        }

        /// <summary>Parses "error,warning". Throws FormatException on unknown names.</summary>
        public void ParseLevels(string text)
        {
            Levels.Clear();
            if (string.IsNullOrWhiteSpace(text)) return;
            foreach (var name in text.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (!LevelNames.TryGetValue(name.Trim(), out var level))
                    throw new FormatException($"Unknown level '{name}'. Use critical, error, warning, info or verbose.");
                Levels.Add(level);
            }
        }

        public string ToXPath()
        {
            var conditions = new List<string>();

            if (EventIdRanges.Count > 0)
                conditions.Add("(" + string.Join(" or ", EventIdRanges.Select(r =>
                    r.From == r.To ? $"EventID={r.From}" : $"(EventID>={r.From} and EventID<={r.To})")) + ")");

            if (Levels.Count > 0)
            {
                // Many "Information" events are logged with level 0 (LogAlways)
                var levels = new SortedSet<int>(Levels);
                if (levels.Contains(4)) levels.Add(0);
                conditions.Add("(" + string.Join(" or ", levels.Select(l => $"Level={l}")) + ")");
            }

            if (FromUtc != null || ToUtc != null)
            {
                var time = new List<string>();
                if (FromUtc != null) time.Add($"@SystemTime>='{FormatTime(FromUtc.Value)}'");
                if (ToUtc != null) time.Add($"@SystemTime<='{FormatTime(ToUtc.Value)}'");
                conditions.Add("TimeCreated[" + string.Join(" and ", time) + "]");
            }

            return conditions.Count == 0 ? "*" : "*[System[" + string.Join(" and ", conditions) + "]]";
        }

        private static string FormatTime(DateTime utc) =>
            utc.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
    }
}
