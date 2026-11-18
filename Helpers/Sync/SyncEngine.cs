using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OpenMRSLite.Helpers.Sync
{
    /// <summary>How far one entity's read got, and whether it hit the page limit.</summary>
    public sealed class EntityProgress
    {
        public DateTime? High { get; set; }

        /// <summary>The primary key of the last row read at High - where the next read resumes.</summary>
        public long HighKey { get; set; } = SyncPosition.NoKey;

        /// <summary>Records one row read. Rows arrive in (change time, key) order, so the last one is the furthest.</summary>
        public void Saw(DateTime? changed, int? key)
        {
            if (!changed.HasValue) return;
            High = changed;
            HighKey = key ?? SyncPosition.NoKey;
        }

        /// <summary>True when the read filled its page, so there is probably more.</summary>
        public bool Saturated { get; set; }

        /// <summary>Records produced.</summary>
        public int Count { get; set; }

        /// <summary>
        /// Rows the query returned, which is what the page limit acts on. Higher
        /// than Count when rows were skipped; saturation is judged on this, or a
        /// page of skipped rows would look like the end of the data.
        /// </summary>
        public int Scanned { get; set; }

        /// <summary>Rows dropped because another row in the same read carried that source_ref.</summary>
        public int Duplicates { get; set; }
    }

    /// <summary>What one read of the source produced.</summary>
    public sealed class SourceBatch
    {
        public List<IngestRecord> Records { get; set; } = new List<IngestRecord>();

        public Dictionary<string, EntityProgress> Progress { get; set; } = new Dictionary<string, EntityProgress>();

        /// <summary>Coded values with no hub equivalent - a vocabulary to extend.</summary>
        public List<string> Unmapped { get; set; } = new List<string>();

        /// <summary>Things the operator should know that are not errors.</summary>
        public List<string> Notes { get; set; } = new List<string>();

        /// <summary>
        /// ART numbers refused for their format, and how many records each held
        /// back. A value somebody has to correct in the facility register.
        /// </summary>
        public Dictionary<string, int> RejectedArtIds { get; set; } =
            new Dictionary<string, int>(StringComparer.Ordinal);

        /// <summary>
        /// ART numbers used by more than one patient, and how many records each
        /// held back. Not sent at all: the hub keys patients on the number, so it
        /// would merge the patients into one. Also for correcting in the register.
        /// </summary>
        public Dictionary<string, int> DuplicateArtIds { get; set; } =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Every patient in the database held back for their ART number, by
        /// PatientId - so the operator can open each one and correct it.
        /// </summary>
        public List<int> NoArtPatients { get; set; } = new List<int>();
        public List<int> BadArtPatients { get; set; } = new List<int>();
        public List<int> DuplicateArtPatients { get; set; } = new List<int>();

        /// <summary>Patients with a death or transfer-out outcome that has no date, so is not sent.</summary>
        public List<int> UndatedOutcomePatients { get; set; } = new List<int>();

        public bool IsEmpty { get { return Records.Count == 0; } }

        public int CountOf(string entity)
        {
            EntityProgress p;
            return Progress.TryGetValue(entity, out p) ? p.Count : 0;
        }

        public bool AnySaturated()
        {
            foreach (var p in Progress.Values) if (p.Saturated) return true;
            return false;
        }
    }

    public interface ISourceAdapter
    {
        /// <summary>Identifies the specific database, for keying the watermark file.</summary>
        string StateKey { get; }

        /// <summary>Entity names this adapter produces, for watermark bookkeeping.</summary>
        IReadOnlyList<string> Entities { get; }

        /// <summary>Null when the source can be read, otherwise why not.</summary>
        string ValidateSource();

        /// <summary>
        /// Reads at most <paramref name="max"/> rows per entity, each from just
        /// after its own position - see WatermarkStore.
        /// </summary>
        Task<SourceBatch> ReadAsync(IReadOnlyDictionary<string, SyncPosition> since, int max, CancellationToken ct);

        /// <summary>
        /// Marks records the hub did not write so the next run sends them again.
        /// Returns how many rows were marked.
        /// </summary>
        int Requeue(IReadOnlyList<NotWrittenRecord> notWritten);
    }

    public sealed class SyncReport
    {
        public int BatchesSent { get; set; }
        public int RecordsSent { get; set; }
        public Dictionary<string, int> PerEntity { get; set; } = new Dictionary<string, int>();
        public List<string> BatchIds { get; set; } = new List<string>();
        public List<string> Unmapped { get; set; } = new List<string>();
        public List<string> Notes { get; set; } = new List<string>();
        public Dictionary<string, int> RejectedArtIds { get; set; } =
            new Dictionary<string, int>(StringComparer.Ordinal);
        public Dictionary<string, int> DuplicateArtIds { get; set; } =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        /// <summary>PatientIds held back for their ART number - see SourceBatch.</summary>
        public SortedSet<int> NoArtPatients { get; set; } = new SortedSet<int>();
        public SortedSet<int> BadArtPatients { get; set; } = new SortedSet<int>();
        public SortedSet<int> DuplicateArtPatients { get; set; } = new SortedSet<int>();
        public SortedSet<int> UndatedOutcomePatients { get; set; } = new SortedSet<int>();

        /// <summary>Records the hub inserted or updated, per entity.</summary>
        public Dictionary<string, int> Applied { get; set; } = new Dictionary<string, int>();

        /// <summary>Of Applied, the records new to the hub. Empty from a hub that does not say.</summary>
        public Dictionary<string, int> Inserted { get; set; } = new Dictionary<string, int>();

        /// <summary>Of Applied, the records the hub already had and replaced with this copy.</summary>
        public Dictionary<string, int> Updated { get; set; } = new Dictionary<string, int>();

        /// <summary>Records already on the hub with a copy as new as this one - left alone.</summary>
        public Dictionary<string, int> Unchanged { get; set; } = new Dictionary<string, int>();

        /// <summary>Visits left out: the patient has a visit that day at another facility.</summary>
        public Dictionary<string, int> Skipped { get; set; } = new Dictionary<string, int>();

        /// <summary>Records the hub did not write; they are sent again on the next run.</summary>
        public List<NotWrittenRecord> NotWritten { get; set; } = new List<NotWrittenRecord>();

        public string StoppedBecause { get; set; }
        public bool DryRun { get; set; }
        public bool HitBatchCap { get; set; }
        public bool Succeeded { get { return StoppedBecause == null; } }

        public string DescribeCounts()
        {
            var parts = new List<string>();
            foreach (var kv in PerEntity) parts.Add(kv.Value + " " + kv.Key + "(s)");
            return parts.Count == 0 ? "nothing" : string.Join(", ", parts);
        }

        /// <summary>
        /// What the hub did with what was sent, one line each; empty when nothing
        /// was sent or the hub only queued it.
        /// </summary>
        public List<string> DescribeWritten()
        {
            var lines = new List<string>();
            if (DryRun || RecordsSent == 0 ||
                (Applied.Count == 0 && Unchanged.Count == 0 && Skipped.Count == 0 && NotWritten.Count == 0))
                return lines;

            lines.Add("On the server:");
            if (Inserted.Count > 0 || Updated.Count > 0)
            {
                lines.Add("  New: " + Describe(Inserted) + ".");
                lines.Add("  Updated (already there, changed here since): " + Describe(Updated) + ".");
            }
            else
                lines.Add("  New or updated: " + Describe(Applied) + ".");
            lines.Add("  Already on the server, left as they were (no newer change here): " + Describe(Unchanged) + ".");
            if (Skipped.Count > 0)
                lines.Add("  Left out - the patient has a visit that day at another facility: " + Describe(Skipped) + ".");
            if (NotWritten.Count > 0)
            {
                var waiting = 0;
                foreach (var n in NotWritten)
                    if (n.Reason != null && n.Reason.Contains("not on the hub")) waiting++;
                lines.Add("  Not written: " + NotWritten.Count + " (" + waiting + " because their patient is not on the " +
                          "server). They are listed in the log with their ART numbers and are sent again on the next sync.");
            }
            return lines;
        }

        /// <summary>
        /// The patients not sent for their ART number, one line per problem:
        /// "Wrong format - (122,134)". Empty when there are none.
        /// </summary>
        public List<string> DescribeHeldPatients()
        {
            var lines = new List<string>();
            if (BadArtPatients.Count > 0)
                lines.Add("Wrong format ART no. - (" + string.Join(",", BadArtPatients) + ")");
            if (NoArtPatients.Count > 0)
                lines.Add("No ART no. - (" + string.Join(",", NoArtPatients) + ")");
            if (DuplicateArtPatients.Count > 0)
                lines.Add("Duplicate ART no. - (" + string.Join(",", DuplicateArtPatients) + ")");
            if (UndatedOutcomePatients.Count > 0)
                lines.Add("Outcome with no date (outcome not sent) - (" + string.Join(",", UndatedOutcomePatients) + ")");
            return lines;
        }

        /// <summary>"12 patient(s), 480 visit(s)" - or "none".</summary>
        public static string Describe(Dictionary<string, int> counts)
        {
            var parts = new List<string>();
            foreach (var kv in counts) if (kv.Value > 0) parts.Add(kv.Value + " " + kv.Key + "(s)");
            return parts.Count == 0 ? "none" : string.Join(", ", parts);
        }

        public static int Total(Dictionary<string, int> counts)
        {
            var n = 0;
            foreach (var v in counts.Values) n += v;
            return n;
        }

        internal void Add(string entity, int n)
        {
            Add(PerEntity, entity, n);
        }

        internal static void Add(Dictionary<string, int> counts, string entity, int n)
        {
            int existing;
            counts.TryGetValue(entity, out existing);
            counts[entity] = existing + n;
        }
    }

    /// <summary>
    /// Reads, batches, sends and advances - the procedure of HubSync.Core's
    /// SyncEngine, ported to this framework version.
    ///
    /// Each entity has its own watermark and advances independently. A
    /// watermark moves only after the hub acknowledges the batch, and a
    /// non-retryable rejection stops the run: re-sending is always safe because
    /// source_ref is unique per source, and skipping never is.
    /// </summary>
    public sealed class SyncEngine
    {
        private readonly SyncOptions _options;
        private readonly ISourceAdapter _adapter;
        private readonly WatermarkStore _watermarks;
        private readonly Action<string> _log;

        public SyncEngine(SyncOptions options, ISourceAdapter adapter, Action<string> log)
        {
            _options = options;
            _adapter = adapter;
            _log = log ?? (_ => { });
            _watermarks = new WatermarkStore(options.StateDirectory, adapter.StateKey);
        }

        public string WatermarkPath { get { return _watermarks.Path_; } }

        public Watermark CurrentWatermark()
        {
            return _watermarks.Read();
        }

        public void ResetWatermark()
        {
            _watermarks.Reset();
        }

        /// <summary>
        /// One run at a time per database. A scheduled headless sync and someone
        /// pressing Sync Now can otherwise overlap, and both would write the same
        /// watermark. A file lock rather than a Mutex: a mutex must be released on
        /// the thread that took it, and an async run finishes on whichever thread
        /// the last await resumed on.
        /// </summary>
        public async Task<SyncReport> RunAsync(bool dryRun, CancellationToken ct)
        {
            System.IO.FileStream runLock;
            try
            {
                runLock = new System.IO.FileStream(_watermarks.Path_ + ".lock", System.IO.FileMode.OpenOrCreate,
                    System.IO.FileAccess.ReadWrite, System.IO.FileShare.None, 1, System.IO.FileOptions.DeleteOnClose);
            }
            catch (System.IO.IOException)
            {
                return new SyncReport
                {
                    DryRun = dryRun,
                    StoppedBecause = "Another sync of this database is already running (possibly the scheduled one). " +
                                     "Try again when it has finished.",
                };
            }

            var report = new SyncReport { DryRun = dryRun };
            using (runLock)
            {
                try
                {
                    return await RunLockedAsync(report, dryRun, ct).ConfigureAwait(false);
                }
                finally
                {
                    // However the run ended - finished, stopped, cancelled - what the
                    // hub did not write is marked for the next one. Only now: marked
                    // mid-run, it would be read again by this run.
                    if (!dryRun) RequeuePending(report.NotWritten);
                }
            }
        }

        /// <summary>
        /// Marks for resending the records the hub did not write: those of this
        /// run, and any a run that never finished left in the watermark file.
        /// The file's list is cleared only once they are marked.
        /// </summary>
        private void RequeuePending(IReadOnlyList<NotWrittenRecord> fromThisRun)
        {
            try
            {
                var w = _watermarks.Read();
                var all = new List<NotWrittenRecord>();
                var seen = new HashSet<string>(StringComparer.Ordinal);
                // This run's records are in the file too, saved as the position
                // moved past them, so the two lists overlap.
                foreach (var list in new[] { w.PendingRequeue, fromThisRun })
                    if (list != null)
                        foreach (var n in list)
                            if (seen.Add(n.Entity + "|" + n.SourceRef + "|" + n.ArtId)) all.Add(n);
                if (all.Count == 0) return;

                var marked = _adapter.Requeue(all);
                _log("Marked " + marked + " row(s) the hub did not write to be sent again.");

                if (w.PendingRequeue != null && w.PendingRequeue.Count > 0)
                {
                    w.PendingRequeue = new List<NotWrittenRecord>();
                    _watermarks.Save(w);
                }
            }
            catch (Exception ex)
            {
                _log("Could not mark the records that were not written for the next sync: " + ex.Message +
                     ". Use Resend everything to send them.");
            }
        }

        /// <summary>
        /// How far ahead of this computer's clock a position may be before the
        /// clock is taken to have been set back. Room for the odd correction of a
        /// few seconds, not for a clock that was wrong by a day.
        /// </summary>
        private static readonly TimeSpan ClockTolerance = TimeSpan.FromMinutes(5);

        private async Task<SyncReport> RunLockedAsync(SyncReport report, bool dryRun, CancellationToken ct)
        {

            var invalid = _options.Validate(requireGateway: !dryRun) ?? _adapter.ValidateSource();
            if (invalid != null)
            {
                report.StoppedBecause = invalid;
                return report;
            }

            // Change times come from this computer's clock. A position later than
            // the clock means it ran ahead and was put back: everything changed
            // since is stamped before the position and would never be read.
            var current = _watermarks.Read();
            var now = DateTime.Now;
            foreach (var entity in _adapter.Entities)
            {
                var at = current.Since(entity);
                if (at > now + ClockTolerance)
                {
                    report.StoppedBecause =
                        "The " + entity + " sync position (" + at.ToString("yyyy-MM-dd HH:mm") + ") is later than " +
                        "this computer's clock (" + now.ToString("yyyy-MM-dd HH:mm") + "). The clock was probably " +
                        "set ahead and then corrected, so changes made since would be skipped. Check the date and " +
                        "time on this computer, then use Resend everything.";
                    return report;
                }
            }

            // Left behind by a run that stopped before it could mark them. Marked
            // now, before the read, so they go in this run.
            if (!dryRun) RequeuePending(new NotWrittenRecord[0]);

            var watermark = _watermarks.Read();
            var since = new Dictionary<string, SyncPosition>();
            foreach (var entity in _adapter.Entities) since[entity] = watermark.Position(entity);

            _log("Watermark: " + _watermarks.Path_);
            foreach (var kv in since)
                _log(kv.Key + ": reading from " + kv.Value + ".");

            using (var client = dryRun ? null : new IngestClient(_options))
            {
                while (true)
                {
                    ct.ThrowIfCancellationRequested();

                    var batch = await _adapter.ReadAsync(since, _options.ReadPageSize, ct).ConfigureAwait(false);

                    // Before the empty check: a note is most likely to arrive on a
                    // batch that read nothing.
                    foreach (var n in batch.Notes)
                        if (!report.Notes.Contains(n)) report.Notes.Add(n);
                    report.NoArtPatients.UnionWith(batch.NoArtPatients);
                    report.BadArtPatients.UnionWith(batch.BadArtPatients);
                    report.DuplicateArtPatients.UnionWith(batch.DuplicateArtPatients);
                    report.UndatedOutcomePatients.UnionWith(batch.UndatedOutcomePatients);

                    // Before anything is sent, so the operator learns about a
                    // rejection while they can still act on it.
                    if (batch.RejectedArtIds.Count > 0)
                    {
                        var heldRecords = 0;
                        foreach (var kv in batch.RejectedArtIds)
                        {
                            int already;
                            report.RejectedArtIds.TryGetValue(kv.Key, out already);
                            report.RejectedArtIds[kv.Key] = already + kv.Value;
                            heldRecords += kv.Value;
                        }

                        _log("NOT SENDING " + batch.RejectedArtIds.Count + " ART number(s) with a malformed format, " +
                             "holding back " + heldRecords + " record(s):");
                        foreach (var kv in batch.RejectedArtIds)
                            _log("  " + kv.Key + "  -  " + ArtNumber.Explain(kv.Key) + "  (" + kv.Value + " record(s))");
                        _log("  Expected " + ArtNumber.Expected + ".");
                    }

                    if (batch.DuplicateArtIds.Count > 0)
                    {
                        // Every read lists every shared number (so the summary names
                        // them even if this run never reached their records), but a
                        // page only logs the ones that actually held something back.
                        var heldRecords = 0;
                        var hit = new List<KeyValuePair<string, int>>();
                        foreach (var kv in batch.DuplicateArtIds)
                        {
                            int already;
                            report.DuplicateArtIds.TryGetValue(kv.Key, out already);
                            report.DuplicateArtIds[kv.Key] = already + kv.Value;
                            heldRecords += kv.Value;
                            if (kv.Value > 0) hit.Add(kv);
                        }

                        if (hit.Count > 0)
                        {
                            _log("NOT SENDING " + hit.Count + " ART number(s) used by more than one patient, " +
                                 "holding back " + heldRecords + " record(s):");
                            foreach (var kv in hit)
                                _log("  " + kv.Key + "  (" + kv.Value + " record(s))");
                            _log("  Give each patient their own ART number in the white card; they sync once it is unique.");
                        }
                    }

                    if (batch.IsEmpty)
                    {
                        _log("Nothing further to read.");
                        break;
                    }

                    foreach (var entity in _adapter.Entities) report.Add(entity, batch.CountOf(entity));
                    foreach (var u in batch.Unmapped)
                        if (!report.Unmapped.Contains(u)) report.Unmapped.Add(u);

                    _log("Read " + batch.Records.Count + ": " + Describe(batch, _adapter.Entities));

                    foreach (var chunk in Chunk(batch.Records, _options.BatchSize))
                    {
                        ct.ThrowIfCancellationRequested();

                        if (dryRun)
                        {
                            report.BatchesSent++;
                            report.RecordsSent += chunk.Count;
                            if (_options.MaxBatches > 0 && report.BatchesSent >= _options.MaxBatches)
                            {
                                report.HitBatchCap = true;
                                break;
                            }
                            continue;
                        }

                        var payload = new IngestBatch
                        {
                            // OpenMRS Lite, as distinct from an OpenMRS facility ("emr"). The hub
                            // stamps it on every row promoted from the batch (hub migration
                            // 20260929100000).
                            source = "lite",
                            // Millisecond precision plus the ordinal, so two batches
                            // sent in the same second remain distinguishable.
                            sourceRef = "openmrs-lite:site" + _options.SiteCode + ":" + _options.FacilityCode + ":" +
                                        DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ") + "#" + (report.BatchesSent + 1),
                            submittedBy = _options.SubmittedBy,
                            records = chunk,
                        };

                        var result = await client.PostAsync(payload, ct).ConfigureAwait(false);
                        if (!result.Ok)
                        {
                            report.StoppedBecause = result.Error;
                            _log("  FAILED: " + result.Error);
                            // Watermarks not advanced: this window is read again next run.
                            return report;
                        }

                        report.BatchesSent++;
                        report.RecordsSent += chunk.Count;
                        if (!string.IsNullOrEmpty(result.BatchId)) report.BatchIds.Add(result.BatchId);
                        _log("  Sent batch " + report.BatchesSent + " (" + chunk.Count + " record(s))" +
                             (string.IsNullOrEmpty(result.BatchId) ? "." : ", hub batch " + result.BatchId + "."));

                        if (!result.Written)
                        {
                            // A hub without direct writing queued the batch instead.
                            _log("    The hub queued this batch rather than writing it; it reaches the " +
                                 "patient and visit tables only when the hub's apply job runs.");
                        }
                        else
                        {
                            foreach (var kv in result.Applied) SyncReport.Add(report.Applied, kv.Key, kv.Value);
                            foreach (var kv in result.Inserted) SyncReport.Add(report.Inserted, kv.Key, kv.Value);
                            foreach (var kv in result.Updated) SyncReport.Add(report.Updated, kv.Key, kv.Value);
                            foreach (var kv in result.Unchanged) SyncReport.Add(report.Unchanged, kv.Key, kv.Value);
                            foreach (var kv in result.Skipped) SyncReport.Add(report.Skipped, kv.Key, kv.Value);
                            report.NotWritten.AddRange(result.NotWritten);

                            _log("    " + (result.Inserted.Count > 0 || result.Updated.Count > 0
                                     ? "New: " + SyncReport.Describe(result.Inserted) +
                                       ". Updated: " + SyncReport.Describe(result.Updated)
                                     : "Written: " + SyncReport.Describe(result.Applied)) +
                                 ". Already up to date: " + SyncReport.Describe(result.Unchanged) +
                                 (result.Skipped.Count > 0 ? ". Left out (visit that day at another facility): " +
                                                             SyncReport.Describe(result.Skipped) : "") +
                                 ". Not written: " + result.NotWritten.Count + ".");
                            foreach (var n in result.NotWritten)
                                _log("    NOT WRITTEN " + n.Entity + " for ART " + (n.ArtId ?? "?") + " - " + n.Reason);
                        }

                        if (_options.MaxBatches > 0 && report.BatchesSent >= _options.MaxBatches)
                        {
                            report.HitBatchCap = true;
                            break;
                        }
                    }

                    // The cap stops before the watermark moves, so the records just
                    // sent are re-read next run rather than skipped.
                    if (report.HitBatchCap) return report;

                    var moved = false;
                    foreach (var entity in _adapter.Entities)
                    {
                        EntityProgress p;
                        if (!batch.Progress.TryGetValue(entity, out p) || !p.High.HasValue) continue;

                        var reached = new SyncPosition(p.High.Value, p.HighKey);
                        if (reached.IsAfter(since[entity]))
                        {
                            since[entity] = reached;
                            watermark.Set(entity, reached);
                            moved = true;
                        }
                    }

                    if (!dryRun)
                    {
                        if (report.BatchIds.Count > 0)
                            watermark.LastBatchId = report.BatchIds[report.BatchIds.Count - 1];
                        watermark.TotalRecordsSent += batch.Records.Count;
                        // Saved with the position that moves past them, so a run
                        // that dies before its end still leaves them to be resent.
                        watermark.PendingRequeue = new List<NotWrittenRecord>(report.NotWritten);
                        _watermarks.Advance(watermark);
                    }

                    // Nothing saturated: every entity ran dry in this window.
                    if (!batch.AnySaturated()) break;

                    if (!moved)
                    {
                        report.StoppedBecause =
                            "The source returned records but no watermark could advance, so the next read would " +
                            "return the same rows. Stopping rather than looping.";
                        return report;
                    }
                }
            }

            return report;
        }

        private static string Describe(SourceBatch batch, IReadOnlyList<string> entities)
        {
            var parts = new List<string>();
            foreach (var e in entities) parts.Add(batch.CountOf(e) + " " + e + "(s)");
            return string.Join(", ", parts);
        }

        internal static IEnumerable<List<IngestRecord>> Chunk(List<IngestRecord> source, int size)
        {
            for (var i = 0; i < source.Count; i += size)
                yield return source.GetRange(i, Math.Min(size, source.Count - i));
        }
    }
}
