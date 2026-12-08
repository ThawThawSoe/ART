using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.IO;
using System.Text;
using OfficeOpenXml;
using OpenMRSLite.Models.Local;

namespace OpenMRSLite.Helpers.Reports
{
    public class MissedAppointmentRow
    {
        public int PatientId { get; set; }
        public string ARTNumber { get; set; }
        public string PatientName { get; set; }
        public string PatientAddress { get; set; }
        public string PatientPhoneNumber { get; set; }
        public string LastRegimenName { get; set; }
        public DateTime LastVisit { get; set; }
        public DateTime NextAppointment { get; set; }
        public int DaysOverdue { get; set; }
        public DateTime LfuDate { get; set; }
        public int DaysToLfu { get; set; }
        public int DaysPastLfu { get; set; }
        public string Status { get; set; }
    }

    public static class MissedAppointmentReport
    {
        public const int LfuDays = 84;

        public static string FormatDate(DateTime date)
        {
            return date.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture);
        }

        public static string ExportFileName(DateTime exportedAt)
        {
            return "Missed_Appointment_List_" + exportedAt.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
        }

        public static void Export(string fileName, IEnumerable<MissedAppointmentRow> patients,
            DateTime exportedAt, bool excel)
        {
            var headers = new[] { "Patient Name", "Last visit", "Next appointment",
                "Days missing / overdue", "Days to LFU", "Address", "Phone Number", "LFU date", "Regimen Name" };
            var rows = patients.Select(row => new object[] { row.PatientName, row.LastVisit,
                row.NextAppointment, row.DaysOverdue, row.DaysToLfu, row.PatientAddress,
                row.PatientPhoneNumber, row.LfuDate, row.LastRegimenName }).ToList();
            if (excel)
            {
                using (var package = new ExcelPackage())
                {
                    var sheet = package.Workbook.Worksheets.Add("Missed_Appointment_" +
                        exportedAt.ToString("ddMMyy", CultureInfo.InvariantCulture));
                    sheet.Cells[1, 1].LoadFromArrays(new[] { headers.Cast<object>().ToArray() }.Concat(rows));
                    sheet.Cells[1, 1, 1, headers.Length].Style.Font.Bold = true;
                    sheet.Cells[1, 1, Math.Max(1, rows.Count + 1), headers.Length].AutoFitColumns(12, 45);
                    foreach (var column in new[] { 2, 3, 8 })
                        sheet.Column(column).Style.Numberformat.Format = "dd-mmm-yyyy";
                    sheet.Column(7).Style.Numberformat.Format = "@";
                    sheet.View.FreezePanes(2, 1);
                    sheet.Cells[1, 1, rows.Count + 1, headers.Length].AutoFilter = true;
                    package.SaveAs(new FileInfo(fileName));
                }
            }
            else
            {
                var lines = new[] { headers.Cast<object>().ToArray() }.Concat(rows)
                    .Select(row => string.Join(",", row.Select(value => CsvCell(value is DateTime
                        ? FormatDate((DateTime)value) : Convert.ToString(value, CultureInfo.InvariantCulture)))));
                File.WriteAllLines(fileName, lines, new UTF8Encoding(true));
            }
        }

        private static string CsvCell(string value)
        {
            value = value ?? string.Empty;
            if (value.Length > 0 && "=+-@".Contains(value[0])) value = "'" + value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        public static List<MissedAppointmentRow> Build(IEnumerable<PatientModel> patients,
            IEnumerable<VisitModel> visits, IEnumerable<OutcomeModel> outcomes, DateTime asOf,
            string siteName = null)
        {
            var today = asOf.Date;
            var latestVisits = visits.Where(v => v.VisitDt.Date <= today)
                .GroupBy(v => v.PatientId).ToDictionary(g => g.Key,
                    g => g.OrderByDescending(v => v.VisitDt).ThenByDescending(v => v.VisitID).First());
            var latestOutcomes = outcomes.Where(o => OutcomeDate(o, today).Date <= today)
                .GroupBy(o => o.PatientId).ToDictionary(g => g.Key,
                    g => g.OrderByDescending(o => OutcomeDate(o, today))
                        .ThenByDescending(o => o.OutcomeId).First());
            var rows = new List<MissedAppointmentRow>();
            foreach (var patient in patients)
            {
                if (!patient.PatientId.HasValue ||
                    (!string.IsNullOrWhiteSpace(siteName) && patient.SiteName != siteName) ||
                    !latestVisits.TryGetValue(patient.PatientId.Value, out var visit)) continue;
                if (visit.NextVisitDt.Year <= 1900 || visit.NextVisitDt.Date >= today) continue;

                if (latestOutcomes.TryGetValue(patient.PatientId.Value, out var outcome))
                {
                    // A later return visit starts a new follow-up episode.
                    if ((outcome.OutcomeType == GlobalVars.EOF_Death ||
                         outcome.OutcomeType == GlobalVars.EOF_TransferOut) &&
                        OutcomeDate(outcome, today).Date >= visit.VisitDt.Date) continue;
                }
                else if (patient.CurrentStatus == GlobalVars.STATUS_DEATH ||
                         patient.CurrentStatus == GlobalVars.STATUS_TOUT) continue;

                var appointment = visit.NextVisitDt.Date;
                var lfuDate = appointment.AddDays(LfuDays);
                if (today >= lfuDate) continue;
                var drugs = (visit.ArtDrugCombined ?? string.Empty).Trim();
                var dosage = (visit.ArtDosageCombined ?? string.Empty).Trim();
                rows.Add(new MissedAppointmentRow
                {
                    PatientId = patient.PatientId.Value,
                    ARTNumber = patient.ArtId,
                    PatientName = patient.Name,
                    PatientAddress = patient.Address,
                    PatientPhoneNumber = patient.PatientPhoneNo,
                    LastRegimenName = drugs.Length == 0 ? string.Empty :
                        (dosage.Length == 0 ? drugs : $"{drugs} ({dosage})"),
                    LastVisit = visit.VisitDt.Date,
                    NextAppointment = appointment,
                    DaysOverdue = (today - appointment).Days,
                    LfuDate = lfuDate,
                    DaysToLfu = Math.Max(0, (lfuDate - today).Days),
                    DaysPastLfu = Math.Max(0, (today - lfuDate).Days),
                    Status = "Missing"
                });
            }
            return rows.OrderByDescending(r => r.DaysOverdue).ThenBy(r => r.PatientName).ToList();
        }

        private static DateTime OutcomeDate(OutcomeModel outcome, DateTime fallback)
        {
            return outcome.OutcomeDt ?? outcome.OutcomeReportDt ??
                (outcome.date_created.Year > 1900 ? outcome.date_created : fallback);
        }
    }
}
