using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OfficeOpenXml;
using SQLite;

namespace OpenMRSLite.Helpers.Sync
{
    /// <summary>
    /// After a sync: every patient in this database, as imported to the hub or
    /// not, and why not. Written to Excel so the facility has a list to work
    /// through.
    ///
    /// "Imported" means the sync has sent the patient and the hub accepted it:
    /// a usable ART number, and a change position at or before where the
    /// watermark now stands. Anything after the watermark was changed since,
    /// marked to go again, or not reached because the run stopped.
    /// </summary>
    public static class SyncPatientReport
    {
        public const string NoArt = "No ART number";
        public const string Duplicate = "Duplicate ART number";
        public const string WrongFormat = "Wrong ART number format";
        public const string Refused = "Not accepted by the server";
        public const string NotYetSent = "Not sent yet";

        public sealed class Row
        {
            public int PatientId { get; set; }
            public string Name { get; set; }
            public string ArtId { get; set; }
            public string Reason { get; set; }
            public string Detail { get; set; }
        }

        public sealed class Result
        {
            public int Total { get; set; }
            public int Imported { get { return Total - NotSynced.Count; } }
            public List<Row> NotSynced { get; set; } = new List<Row>();

            /// <summary>
            /// Death and transfer-out outcomes not sent because they have no date.
            /// The patient may well be imported; this outcome is not.
            /// </summary>
            public List<Row> UndatedOutcomes { get; set; } = new List<Row>();

            /// <summary>Not synced, per reason, in the order the reasons are checked.</summary>
            public List<KeyValuePair<string, int>> ByReason()
            {
                return new[] { NoArt, Duplicate, WrongFormat, Refused, NotYetSent }
                    .Select(r => new KeyValuePair<string, int>(r, NotSynced.Count(x => x.Reason == r)))
                    .Where(kv => kv.Value > 0)
                    .ToList();
            }
        }

        private class PatientRow
        {
            public int PatientId { get; set; }
            public string Name { get; set; }
            public string ArtId { get; set; }
            public DateTime? LastUpdated { get; set; }
        }

        private class UndatedOutcome
        {
            public int PatientId { get; set; }
            public int OutcomeType { get; set; }
        }

        /// <param name="position">Where the patients' watermark stands after the run.</param>
        /// <param name="refused">Records the hub did not write in this run.</param>
        public static Result Build(SQLiteConnection db, SyncPosition position, IEnumerable<NotWrittenRecord> refused)
        {
            var patients = db.Query<PatientRow>("SELECT PatientId, Name, ArtId, LastUpdated FROM Patients ORDER BY PatientId");

            // The same comparison the sync uses: trimmed, case-insensitive.
            var byArt = patients
                .Where(p => !string.IsNullOrWhiteSpace(p.ArtId))
                .GroupBy(p => p.ArtId.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.Select(p => p.PatientId).ToList(), StringComparer.OrdinalIgnoreCase);

            // The hub's reasons, per ART number: "patient: ..." or "3 visit(s): ...".
            var refusedByArt = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var g in (refused ?? Enumerable.Empty<NotWrittenRecord>())
                         .Where(n => !string.IsNullOrWhiteSpace(n.ArtId))
                         .GroupBy(n => new { Art = n.ArtId.Trim().ToUpperInvariant(), n.Entity, n.Reason }))
            {
                List<string> reasons;
                if (!refusedByArt.TryGetValue(g.Key.Art, out reasons)) refusedByArt[g.Key.Art] = reasons = new List<string>();
                var what = g.Key.Entity == SyncEntities.Patient ? "patient" : g.Count() + " " + g.Key.Entity + "(s)";
                reasons.Add(what + ": " + (g.Key.Reason ?? "no reason given"));
            }

            var result = new Result { Total = patients.Count };
            foreach (var p in patients)
            {
                var row = new Row { PatientId = p.PatientId, Name = p.Name ?? "", ArtId = p.ArtId ?? "" };
                var art = string.IsNullOrWhiteSpace(p.ArtId) ? null : p.ArtId.Trim();
                List<int> holders;
                List<string> hubReasons;

                if (art == null)
                {
                    row.Reason = NoArt;
                    row.Detail = "Enter the ART number in the white card.";
                }
                else if (byArt.TryGetValue(art, out holders) && holders.Count > 1)
                {
                    row.Reason = Duplicate;
                    row.Detail = "Also used by patient " + string.Join(", ", holders.Where(id => id != p.PatientId)) +
                                 ". Give each patient their own number.";
                }
                else if (!ArtNumber.IsValid(art))
                {
                    row.Reason = WrongFormat;
                    row.Detail = ArtNumber.Explain(p.ArtId) + ". Correct it with Check ART numbers.";
                }
                else if (refusedByArt.TryGetValue(art.ToUpperInvariant(), out hubReasons))
                {
                    row.Reason = Refused;
                    row.Detail = string.Join("; ", hubReasons) + ". Sent again on the next sync.";
                }
                else if (!p.LastUpdated.HasValue ||
                         new SyncPosition(p.LastUpdated.Value, p.PatientId).IsAfter(position))
                {
                    row.Reason = NotYetSent;
                    row.Detail = "Changed since it was last sent, or the sync stopped before reaching it. " +
                                 "Goes on the next sync.";
                }
                else continue;

                result.NotSynced.Add(row);
            }

            // The same test LiteSourceAdapter.ReadOutcomes applies.
            var dated = new DateTime(1901, 1, 1).Ticks;
            var names = patients.ToDictionary(p => p.PatientId);
            foreach (var o in db.Query<UndatedOutcome>(
                         "SELECT PatientId, OutcomeType FROM Outcomes WHERE OutcomeType IN (?, ?) " +
                         "AND (OutcomeDt IS NULL OR OutcomeDt < ?) AND (OutcomeReportDt IS NULL OR OutcomeReportDt < ?) " +
                         "ORDER BY PatientId",
                         GlobalVars.EOF_Death, GlobalVars.EOF_TransferOut, dated, dated))
            {
                PatientRow p;
                names.TryGetValue(o.PatientId, out p);
                result.UndatedOutcomes.Add(new Row
                {
                    PatientId = o.PatientId,
                    Name = p == null ? "" : p.Name ?? "",
                    ArtId = p == null ? "" : p.ArtId ?? "",
                    Reason = o.OutcomeType == GlobalVars.EOF_Death ? "Death" : "Transfer out",
                    Detail = "No outcome date and no report date. Enter the date; the outcome goes on the next sync."
                });
            }

            return result;
        }

        /// <summary>Writes the workbook into <paramref name="folder"/> and returns its path.</summary>
        public static string Write(Result result, SyncReport report, SyncOptions options, string folder)
        {
            Directory.CreateDirectory(folder);
            var now = DateTime.Now;
            var path = Path.Combine(folder, "SyncReport_" + (options.SiteCode ?? "site") + "_" +
                                            now.ToString("yyyyMMdd_HHmmss") + ".xlsx");

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using (var p = new ExcelPackage(new FileInfo(path)))
            {
                var ws = p.Workbook.Worksheets.Add("Summary");
                var r = 1;
                Action<string, object> line = (label, value) =>
                {
                    ws.Cells[r, 1].Value = label;
                    ws.Cells[r, 2].Value = value;
                    r++;
                };

                ws.Cells[r, 1].Value = "Sync report";
                ws.Cells[r, 1].Style.Font.Bold = true;
                ws.Cells[r, 1].Style.Font.Size = 14;
                r += 2;

                line("Date", now.ToString("dd-MMM-yyyy HH:mm"));
                line("Facility", options.FacilityCode + (string.IsNullOrWhiteSpace(options.FacilityName) ? "" : " - " + options.FacilityName));
                line("Site code", options.SiteCode);
                line("Run by", options.SubmittedBy);
                line("Result", report.Succeeded
                    ? (report.HitBatchCap ? "Stopped at the batch limit; run again to send the rest" : "Finished")
                    : "Stopped: " + report.StoppedBecause);
                r++;

                var totalRow = r;
                line("Total patients", result.Total);
                line("Imported to the server", result.Imported);
                line("Not synced", result.NotSynced.Count);
                ws.Cells[totalRow, 1, r - 1, 2].Style.Font.Bold = true;
                foreach (var kv in result.ByReason())
                    line("    " + kv.Key, kv.Value);
                line("Outcomes not sent - no date (see sheet)", result.UndatedOutcomes.Count);
                r++;

                ws.Cells[r, 1].Value = "This sync";
                ws.Cells[r, 1].Style.Font.Bold = true;
                r++;
                line("Records sent", report.RecordsSent);
                line("Sent", report.DescribeCounts());
                if (report.Inserted.Count > 0 || report.Updated.Count > 0)
                {
                    line("New on the server", SyncReport.Describe(report.Inserted));
                    line("Updated on the server", SyncReport.Describe(report.Updated));
                }
                else
                    line("New or updated on the server", SyncReport.Describe(report.Applied));
                line("Already on the server, left as they were", SyncReport.Describe(report.Unchanged));
                line("Left out (visit that day at another facility)", SyncReport.Describe(report.Skipped));
                line("Not accepted by the server", report.NotWritten.Count);

                ws.Column(1).Width = 42;
                ws.Column(2).Width = 60;

                var list = p.Workbook.Worksheets.Add("Not synced patients");
                var headers = new[] { "Patient Id", "Patient Name", "ART Number", "Reason", "Detail" };
                for (int c = 0; c < headers.Length; c++) list.Cells[1, c + 1].Value = headers[c];
                list.Cells[1, 1, 1, headers.Length].Style.Font.Bold = true;

                var row = 2;
                foreach (var item in result.NotSynced)
                {
                    list.Cells[row, 1].Value = item.PatientId;
                    list.Cells[row, 2].Value = item.Name;
                    // kept as text so Excel cannot reinterpret a malformed number as a date
                    list.Cells[row, 3].Style.Numberformat.Format = "@";
                    list.Cells[row, 3].Value = item.ArtId;
                    list.Cells[row, 4].Value = item.Reason;
                    list.Cells[row, 5].Value = item.Detail;
                    row++;
                }

                if (row > 2)
                {
                    list.Cells[1, 1, row - 1, headers.Length].AutoFilter = true;
                    list.Cells[1, 1, row - 1, 4].AutoFitColumns();
                }
                list.Column(5).Width = 90;
                list.View.FreezePanes(2, 1);

                var outs = p.Workbook.Worksheets.Add("Outcomes not sent");
                var outHeaders = new[] { "Patient Id", "Patient Name", "ART Number", "Outcome", "Reason" };
                for (int c = 0; c < outHeaders.Length; c++) outs.Cells[1, c + 1].Value = outHeaders[c];
                outs.Cells[1, 1, 1, outHeaders.Length].Style.Font.Bold = true;
                var orow = 2;
                foreach (var item in result.UndatedOutcomes)
                {
                    outs.Cells[orow, 1].Value = item.PatientId;
                    outs.Cells[orow, 2].Value = item.Name;
                    outs.Cells[orow, 3].Style.Numberformat.Format = "@";
                    outs.Cells[orow, 3].Value = item.ArtId;
                    outs.Cells[orow, 4].Value = item.Reason;
                    outs.Cells[orow, 5].Value = item.Detail;
                    orow++;
                }
                if (orow > 2) outs.Cells[1, 1, orow - 1, 4].AutoFitColumns();
                outs.Column(5).Width = 80;
                outs.View.FreezePanes(2, 1);

                p.Save();
            }

            return path;
        }
    }
}
