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
        public int No { get; set; }
        public int PatientId { get; set; }
        public string ARTNumber { get; set; }
        public string PatientName { get; set; }
        public string ServiceDeliveryPoint { get; set; }
        public string ServiceDeliveryTownship { get; set; }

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
        public const int MissingDays = 84;
        public const int LfuDays = MissingDays + 1;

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
            var headers = new[] { "No.", "Service Delivery Point", "Service Delivery Township", "Registration No.", "Patient Name", "Last visit", "Next appointment",
                "Days missing / overdue", "Days to LFU", "Address", "Phone No.", "LFU date", "Regimen Name" };
            var rows = patients.Select((row, index) => new object[] { index + 1, row.ServiceDeliveryPoint, row.ServiceDeliveryTownship, row.ARTNumber, row.PatientName, row.LastVisit,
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
                    foreach (var column in new[] { 6, 7, 12 })
                        sheet.Column(column).Style.Numberformat.Format = "dd-mmm-yyyy";
                    sheet.Column(4).Style.Numberformat.Format = "@";
                    sheet.Column(11).Style.Numberformat.Format = "@";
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

        public static void ExportLossToFollowUpExcel(string fileName,
            IEnumerable<MissedAppointmentRow> patients, DateTime exportedAt)
        {
            var headers = new[] { "No.", "Service Delivery Point", "Service Delivery Township", "Registration No.", "Patient Name", "Last visit", "Next appointment", "Days overdue",
                "LFU date", "Days past LFU","Regiment", "Patient Address", "Patient Phone Number" };
            var rows = patients.Select((row, index) => new object[] { index + 1, row.ServiceDeliveryPoint, row.ServiceDeliveryTownship, row.ARTNumber, row.PatientName, row.LastVisit,
                row.NextAppointment, row.DaysOverdue, row.LfuDate, row.DaysPastLfu,row.LastRegimenName,
                row.PatientAddress, row.PatientPhoneNumber }).ToList();
            using (var package = new ExcelPackage())
            {
                var sheet = package.Workbook.Worksheets.Add("Loss_To_Follow_Up_" +
                    exportedAt.ToString("ddMMyy", CultureInfo.InvariantCulture));
                sheet.Cells[1, 1].LoadFromArrays(new[] { headers.Cast<object>().ToArray() }.Concat(rows));
                sheet.Cells[1, 1, 1, headers.Length].Style.Font.Bold = true;
                foreach (var column in new[] { 6, 7, 9 })
                    sheet.Column(column).Style.Numberformat.Format = "dd-mmm-yyyy";
                sheet.Column(4).Style.Numberformat.Format = "@";
                sheet.Column(13).Style.Numberformat.Format = "@";
                sheet.Cells[1, 1, rows.Count + 1, headers.Length].AutoFitColumns(12, 45);
                sheet.Cells[1, 1, rows.Count + 1, headers.Length].AutoFilter = true;
                sheet.View.FreezePanes(2, 1);
                package.SaveAs(new FileInfo(fileName));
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
            return BuildFollowUp(patients, visits, outcomes, asOf, siteName, false);
        }

        public static List<MissedAppointmentRow> BuildLossToFollowUp(IEnumerable<PatientModel> patients,
            IEnumerable<VisitModel> visits, IEnumerable<OutcomeModel> outcomes, DateTime asOf,
            string siteName = null)
        {
            return BuildFollowUp(patients, visits, outcomes, asOf, siteName, true);
        }

        private static List<MissedAppointmentRow> BuildFollowUp(IEnumerable<PatientModel> patients,
            IEnumerable<VisitModel> visits, IEnumerable<OutcomeModel> outcomes, DateTime asOf,
            string siteName, bool lossToFollowUp)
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
                if (lossToFollowUp ? today < lfuDate : today >= lfuDate) continue;
                var drugs = (visit.ArtDrugCombined ?? string.Empty).Trim();
                var dosage = (visit.ArtDosageCombined ?? string.Empty).Trim();
                rows.Add(new MissedAppointmentRow
                {
                    PatientId = patient.PatientId.Value,
                    ARTNumber = patient.ArtId,
                    PatientName = patient.Name,
                    ServiceDeliveryPoint = patient.ServiceDeliveryPoint,
                    ServiceDeliveryTownship = patient.ServiceDeliveryTowhship,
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
                    Status = lossToFollowUp ? "LFU" : "Missing"
                });
            }
            var orderedRows = rows.OrderByDescending(r => r.DaysOverdue).ThenBy(r => r.PatientName).ToList();
            for (int index = 0; index < orderedRows.Count; index++)
                orderedRows[index].No = index + 1;
            return orderedRows;
        }

        private static DateTime OutcomeDate(OutcomeModel outcome, DateTime fallback)
        {
            return outcome.OutcomeDt ?? outcome.OutcomeReportDt ??
                (outcome.date_created.Year > 1900 ? outcome.date_created : fallback);
        }
    }
}
