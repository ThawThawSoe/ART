using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;

namespace OpenMRSLite.Helpers.Sync
{
    /// <summary>
    /// Where one entity's read resumes: the change time of the last row read,
    /// and that row's primary key to break ties between rows stamped alike.
    /// </summary>
    public struct SyncPosition
    {
        /// <summary>
        /// The key of a position with no row behind it. Lower than any real key,
        /// so every row at the position's time is read - which is also how a
        /// watermark written before keys were recorded is resumed.
        /// </summary>
        public const long NoKey = -1;

        public DateTime At;
        public long Key;

        public SyncPosition(DateTime at, long key)
        {
            At = at;
            Key = key;
        }

        /// <summary>True when this position is further on than <paramref name="other"/>.</summary>
        public bool IsAfter(SyncPosition other)
        {
            return At > other.At || (At == other.At && Key > other.Key);
        }

        public override string ToString()
        {
            return At.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture) +
                   (Key == NoKey ? "" : " (after row " + Key + ")");
        }
    }

    public sealed class Watermark
    {
        public static readonly DateTime Beginning = new DateTime(1900, 1, 1);

        // Full tick precision. HubSync stores whole seconds because MySQL 5.5
        // datetime has nothing finer; LastUpdated here is .NET ticks, and
        // truncating it to the second would re-read, on every run, every row
        // stamped in the same second as the last one read - and could wedge on
        // a bulk import that stamped more than a page of rows in that second.
        private const string Format = "yyyy-MM-ddTHH:mm:ss.fffffff";

        /// <summary>
        /// One position per entity, because they are read with independent page
        /// limits and drain at very different rates. A single shared position
        /// either skips the slower entity's rows or re-reads the faster one's.
        ///
        /// Stored as local wall-clock text with no zone, matching LastUpdated,
        /// which the database triggers write in local time.
        /// </summary>
        public Dictionary<string, string> Entities { get; set; } = new Dictionary<string, string>();

        /// <summary>
        /// The primary key of the last row read at each entity's position. With
        /// it the next read starts after that row rather than at its change time,
        /// so the rows at the boundary are not sent again on every run. Missing
        /// in a watermark written before it existed: the boundary is then read
        /// once more, inclusively, as it always was.
        /// </summary>
        public Dictionary<string, long> Keys { get; set; } = new Dictionary<string, long>();

        /// <summary>
        /// Records the hub did not write, saved with the position that moved past
        /// them. They are marked to be sent again when the run ends; if it never
        /// gets that far - power cut, process killed - the next run marks them
        /// before it reads, so they are not skipped.
        /// </summary>
        public List<NotWrittenRecord> PendingRequeue { get; set; } = new List<NotWrittenRecord>();

        public string LastBatchId { get; set; }

        public DateTime? LastRunUtc { get; set; }

        public long TotalRecordsSent { get; set; }

        public DateTime Since(string entity)
        {
            string raw;
            if (Entities == null || !Entities.TryGetValue(entity, out raw) || string.IsNullOrWhiteSpace(raw))
                return Beginning;

            DateTime parsed;
            return DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed)
                ? parsed
                : Beginning;
        }

        public SyncPosition Position(string entity)
        {
            long key;
            return new SyncPosition(Since(entity),
                Keys != null && Keys.TryGetValue(entity, out key) ? key : SyncPosition.NoKey);
        }

        public void Set(string entity, SyncPosition position)
        {
            if (Entities == null) Entities = new Dictionary<string, string>();
            if (Keys == null) Keys = new Dictionary<string, long>();
            Entities[entity] = position.At.ToString(Format, CultureInfo.InvariantCulture);
            Keys[entity] = position.Key;
        }

        /// <summary>For display.</summary>
        public string Describe()
        {
            if (Entities == null || Entities.Count == 0) return null;
            var parts = new List<string>();
            foreach (var kv in Entities)
                parts.Add(kv.Key + " to " + Since(kv.Key).ToString("yyyy-MM-dd HH:mm:ss"));
            return string.Join(", ", parts);
        }
    }

    /// <summary>
    /// Remembers how far the last run got, so an interrupted sync resumes
    /// rather than restarts.
    ///
    /// The next run reads from just after the last row read - its change time,
    /// then its key - so nothing at the boundary is skipped or sent twice.
    /// Re-reading would be harmless, since the hub upserts on (entity,
    /// source_ref); skipping is data loss.
    /// </summary>
    public sealed class WatermarkStore
    {
        private readonly string _path;

        /// <param name="stateKey">Identifies the specific database. Two databases must not share a file.</param>
        public WatermarkStore(string directory, string stateKey)
        {
            var dir = string.IsNullOrWhiteSpace(directory)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                               "OpenMRSLite", "HubSync")
                : directory;
            Directory.CreateDirectory(dir);
            _path = Path.Combine(dir, "watermark-" + Sanitise(stateKey) + ".json");
        }

        // Deliberately no fallback to another file when this one is missing: a
        // second database inheriting the first one's position reads nothing and
        // says nothing. Missing means the beginning, which is correct for a new
        // database and merely slow for a renamed one.

        public string Path_ { get { return _path; } }

        public Watermark Read()
        {
            if (!File.Exists(_path)) return new Watermark();
            try
            {
                return JsonConvert.DeserializeObject<Watermark>(File.ReadAllText(_path)) ?? new Watermark();
            }
            catch (Exception)
            {
                // A corrupt watermark must not silently become "sync everything
                // from 1900" without the operator knowing.
                throw new InvalidOperationException(
                    "The watermark file at " + _path + " could not be read. Delete it to force a full " +
                    "re-sync, or restore it from backup. It is not being overwritten automatically.");
            }
        }

        /// <summary>
        /// Written only after the hub has accepted the batch, so a process that
        /// dies mid-run re-sends rather than skips.
        /// </summary>
        public void Advance(Watermark w)
        {
            w.LastRunUtc = DateTime.UtcNow;
            Save(w);
        }

        /// <summary>Writes the watermark as it is, without counting it as a run.</summary>
        public void Save(Watermark w)
        {
            var tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonConvert.SerializeObject(w, Formatting.Indented));
            // Replace rather than write in place: a half-written watermark is
            // worse than an old one.
            if (File.Exists(_path)) File.Delete(_path);
            File.Move(tmp, _path);
        }

        /// <summary>Forgets this database's position, so the next sync resends everything.</summary>
        public void Reset()
        {
            if (File.Exists(_path)) File.Delete(_path);
        }

        private static string Sanitise(string name)
        {
            foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '-');
            return name;
        }
    }
}
