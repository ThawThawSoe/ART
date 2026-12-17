using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using OfficeOpenXml;
using OpenMRSLite.Models.Local;

namespace OpenMRSLite.Helpers.Reports
{
    public class AllPatientReportRow
    {
        public int No { get; set; }
        public int PatientId { get; set; }
        public string ARTNumber { get; set; }
        public string Name { get; set; }
        public DateTime? LastVisit { get; set; }
        public DateTime? NextAppointment { get; set; }
        public string WeightHeight { get; set; }
        public string WhoStage { get; set; }
        public string PregnancyAndFp { get; set; }
        public string OpportunisticInfections { get; set; }
        public string Cpt { get; set; }
        public string TbStatus { get; set; }
        public string Ipt { get; set; }
        public string Regimen { get; set; }
        public string Adherence { get; set; }
        public string SideEffects { get; set; }
        public string LabResults { get; set; }
        public int? Cd4 { get; set; }
        public string ViralLoad { get; set; }
        public string ReferredToCoc { get; set; }
        public string TreatmentOutcome { get; set; }
        public bool IsLfuOutcomeMismatch { get; set; }
        public string OutcomeWarning { get; set; }
    }

    public static class AllPatientReport
    {
        public static List<AllPatientReportRow> Build(IEnumerable<PatientModel> patients,
            IEnumerable<VisitModel> visits, string siteName = null)
        {
            return BuildWithOutcomes(patients, visits, Enumerable.Empty<OutcomeModel>(), siteName);
        }

        public static List<AllPatientReportRow> BuildWithOutcomes(IEnumerable<PatientModel> patients,
            IEnumerable<VisitModel> visits, IEnumerable<OutcomeModel> outcomes, string siteName = null)
        {
            var today = DateTime.Today;
            var latestOutcomes = outcomes.GroupBy(o => o.PatientId).ToDictionary(g => g.Key,
                g => g.OrderByDescending(o => o.OutcomeReportDt ?? o.OutcomeDt ?? o.date_created)
                    .ThenByDescending(o => o.OutcomeId).First());
            var latest = visits.GroupBy(v => v.PatientId).ToDictionary(g => g.Key,
                g => g.OrderByDescending(v => v.VisitDt).ThenByDescending(v => v.VisitID).First());
            var effects = GlobalVars.sideEffectsDict.ToDictionary(p => p.Value, p => p.Key, StringComparer.OrdinalIgnoreCase);
            var rows = new List<AllPatientReportRow>();
            foreach (var patient in patients.Where(p => p.PatientId.HasValue &&
                (string.IsNullOrWhiteSpace(siteName) || p.SiteName == siteName)).OrderBy(p => p.Name).ThenBy(p => p.PatientId))
            {
                var row = new AllPatientReportRow { No = rows.Count + 1, PatientId = patient.PatientId.Value, ARTNumber = patient.ArtId, Name = patient.Name };
                if (latestOutcomes.TryGetValue(row.PatientId, out var outcome))
                    row.TreatmentOutcome = outcome.OutcomeType == GlobalVars.EOF_Death ? "Death" :
                        outcome.OutcomeType == GlobalVars.EOF_LFU ? "Loss to follow-up" :
                        outcome.OutcomeType == GlobalVars.EOF_TransferOut ? "Transferred out" :
                        outcome.OutcomeType == 0 ? string.Empty : "Outcome " + outcome.OutcomeType;
                
                if (latest.TryGetValue(row.PatientId, out var visit))
                {
                    row.LastVisit = ValidDate(visit.VisitDt);
                    row.NextAppointment = ValidDate(visit.NextVisitDt);
                    if ((outcome == null || outcome.OutcomeType == 0) && row.NextAppointment.HasValue)
                    {
                        int daysOverdue = (today - row.NextAppointment.Value.Date).Days;
                        row.TreatmentOutcome = daysOverdue <= 0 ? "Regular follow-up" :
                            daysOverdue <= MissedAppointmentReport.MissingDays ? "Missed to follow-up" : "Loss to follow-up";
                    }
                    // Only a recorded LFU outcome is checked for a mismatch.
                    //if (outcome != null && outcome.OutcomeType == GlobalVars.EOF_LFU && row.NextAppointment.HasValue)
                    //{
                    //    int daysOverdue = (today - row.NextAppointment.Value.Date).Days;
                    //    if (daysOverdue <= MissedAppointmentReport.MissingDays)
                    //    {
                    //        row.IsLfuOutcomeMismatch = true;
                    //        row.TreatmentOutcome = "Loss to follow-up ⚠";
                    //        row.OutcomeWarning = "Recorded outcome: Loss to follow-up. The latest next appointment is " +
                    //            MissedAppointmentReport.FormatDate(row.NextAppointment.Value) +
                    //            "; the patient is not more than 84 days overdue. Please verify the outcome and appointment dates.";
                    //    }
                    //}
                    row.WeightHeight =  visit.Weight.ToString("0.##", CultureInfo.InvariantCulture) +
                        "/" + visit.Height.ToString(CultureInfo.InvariantCulture) ;
                    row.WhoStage = visit.WHOStage > 0 ? "Stage " + visit.WHOStage : string.Empty;
                    var pregnancy = new List<string> { patient.Gender == 1 ? "N/A" : YesNo(visit.Pregnancy) };
                    if (visit.EDD.HasValue) pregnancy.Add("EDD: " + MissedAppointmentReport.FormatDate(visit.EDD.Value));
                    if (visit.FamilyPlanning > 0) pregnancy.Add("FP: " + Lookup(GlobalVars.FamilyPlanningDict, visit.FamilyPlanning));
                    row.PregnancyAndFp = string.Join("; ", pregnancy);
                    row.OpportunisticInfections = Selection(visit.OI, visit.OiOther, GlobalVars.oiDcit);
                    row.Cpt = YesNo(visit.CPT);
                    row.TbStatus = visit.TBStatus == 1 ? "No TB" : visit.TBStatus == 2 ? "TB" : visit.TBStatus == 3 ? "Not Done" : string.Empty;
                    row.Ipt = YesNo(visit.IPTDecision ?? visit.IPT);
                    var drug = (visit.ArtDrugCombined ?? string.Empty).Trim();
                    var dose = (visit.ArtDosageCombined ?? string.Empty).Trim();
                    row.Regimen = drug.Length > 0 ? (dose.Length > 0 ? drug + " (" + dose + ")" : drug) :
                        visit.ArtLine == 4 ? "Stopped ART" : visit.ArtLine == 5 ? "Pre ART" : string.Empty;
                    row.Adherence = visit.ARTAdherence == 1 ? ">95%" : visit.ARTAdherence == 2 ? "80–95%" : visit.ARTAdherence == 3 ? "<80%" : string.Empty;
                    row.SideEffects = Selection(visit.ARTSideEffects, visit.ARTSideEffectsOther, effects);
                    row.Cd4 = visit.CD4;
                    var vl = visit.VLResult == 1 ? "Detected" : visit.VLResult == 2 || visit.VLResult == 3 ? "Not Detected" : string.Empty;
                    row.ViralLoad = visit.VL.HasValue ? (vl.Length > 0 ? vl + ": " : "") + visit.VL.Value : vl;
                    row.LabResults = Labs(visit);
                    // CoC referral has no source field in the current VisitModel.
                    row.ReferredToCoc = string.Empty;
                }
                rows.Add(row);
            }
            return rows;
        }

        private static DateTime? ValidDate(DateTime date) { return date.Year > 1900 ? (DateTime?)date.Date : null; }
        private static string YesNo(bool value) { return value ? "Yes" : "No"; }
        private static string Lookup(IDictionary<int, string> values, int key)
        {
            if (key <= 0) return string.Empty;
            return values.TryGetValue(key, out var label) ? label : key.ToString(CultureInfo.InvariantCulture);
        }
        private static string Selection(string selected, string other, IDictionary<string, string> values)
        {
            var labels = (selected ?? string.Empty).Split(new[] { ',', '|' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim()).Where(s => !s.Equals("Other", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(other))
                .Select(s => values.TryGetValue(s, out var name) ? name : s).ToList();
            if (!string.IsNullOrWhiteSpace(other)) labels.Add("Other: " + other.Trim());
            return string.Join("; ", labels);
        }
        private static string Labs(VisitModel v)
        {
            var labels = new List<string>();
            AddLab(labels, "Hb", v.Hb); AddLab(labels, "AST", v.AST); AddLab(labels, "ALT", v.ALT);
            AddLab(labels, "TLC", v.TLC); AddLab(labels, "Creatinine", v.Cr); AddLab(labels, "WBC", v.WBC);
            AddLab(labels, "Platelets", v.Platelet); AddLab(labels, "RBS", v.RBS);
            AddLab(labels, "CXR", v.CXR); AddLab(labels, "CXR other", v.CXR_OTHER);
            AddLab(labels, "Gene Xpert", v.Gene_Xpert); AddLab(labels, "Sputum", v.Sputum);
            //AddLab(labels, "HBV", v.HBV.HasValue ? (v.HBV.Value ? "Positive" : "Negative") : null);
            //AddLab(labels, "HCV", v.HCV.HasValue ? (v.HCV.Value ? "Positive" : "Negative") : null);
            //AddLab(labels, "Truenat", Lookup(GlobalVars.labTruenetDict, v.LabTruenet));
            //AddLab(labels, "TB LAM", Lookup(GlobalVars.labResultDefault, v.LabTBLam));
            //AddLab(labels, "Syphilis", Lookup(GlobalVars.labResultDefault, v.LabSyphilis));
            //AddLab(labels, "Pregnancy test", Lookup(GlobalVars.labResultDefault, v.LabPregnancy));
            //AddLab(labels, "CrAg", Lookup(GlobalVars.labResultDefault, v.LabCrAg));
            return string.Join("; ", labels);
        }
        private static void AddLab(List<string> labels, string name, object value)
        {
            var text = Convert.ToString(value, CultureInfo.InvariantCulture);
            if (!string.IsNullOrWhiteSpace(text)) labels.Add(name + ": " + text);
        }

        public static void Export(string fileName, IEnumerable<AllPatientReportRow> patients, DateTime exportedAt, bool excel)
        {
            var headers = new[] { "No.", "Registration No.", "Name", "Date of visit", "Next visit date", "Weight and height", "WHO stage",
                "Pregnancy / EDD / FP method", "Opportunistic infections", "CPT", "TB status", "IPT / TPT",
                "Regimen and dose", "Adherence", "ART side effects", "Lab results", "CD4", "Viral Load", "Referred to CoC", "Treatment Outcome" };
            var rows = patients.Select((r, i) => new object[] { i + 1, r.ARTNumber, r.Name, r.LastVisit, r.NextAppointment, r.WeightHeight,
                r.WhoStage, r.PregnancyAndFp, r.OpportunisticInfections, r.Cpt, r.TbStatus, r.Ipt, r.Regimen,
                r.Adherence, r.SideEffects, r.LabResults, r.Cd4, r.ViralLoad, r.ReferredToCoc, r.TreatmentOutcome }).ToList();
            if (excel)
            {
                using (var package = new ExcelPackage())
                {
                    var sheet = package.Workbook.Worksheets.Add("All_Patient_List_" + exportedAt.ToString("ddMMyy", CultureInfo.InvariantCulture));
                    sheet.Cells[1, 1].LoadFromArrays(new[] { headers.Cast<object>().ToArray() }.Concat(rows));
                    sheet.Cells[1, 1, 1, headers.Length].Style.Font.Bold = true;
                    sheet.Column(4).Style.Numberformat.Format = sheet.Column(5).Style.Numberformat.Format = "dd-mmm-yyyy";
                    sheet.Column(2).Style.Numberformat.Format = "@";
                    sheet.Cells[1, 1, rows.Count + 1, headers.Length].AutoFitColumns(12, 45);
                    sheet.Cells[1, 1, rows.Count + 1, headers.Length].AutoFilter = true;
                    sheet.View.FreezePanes(2, 4);
                    package.SaveAs(new FileInfo(fileName));
                }
            }
            else
            {
                File.WriteAllLines(fileName, new[] { headers.Cast<object>().ToArray() }.Concat(rows)
                    .Select(row => string.Join(",", row.Select(CsvCell))), new UTF8Encoding(true));
            }
        }
        private static string CsvCell(object value)
        {
            var text = value is DateTime ? MissedAppointmentReport.FormatDate((DateTime)value) : Convert.ToString(value, CultureInfo.InvariantCulture);
            if (text.Length > 0 && "=+-@".Contains(text[0])) text = "'" + text;
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        }
    }
}
