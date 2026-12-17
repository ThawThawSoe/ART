using OfficeOpenXml;
using OfficeOpenXml.Style;
using OpenMRSLite.DAL;
using OpenMRSLite.Models.Local;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace OpenMRSLite.Helpers.Import
{
    /// <summary>
    /// Imports the legacy "ART Cohort Data" workbook (first sheet = patients,
    /// second sheet = visits, whatever their names; headers in row 2; column
    /// counts must match the sample file) using the rules confirmed in
    /// docs/ART_Legacy_Import_Mapping_Check.xlsx.
    ///
    /// Validate() checks every row first. Rows with errors are filled red (and rows
    /// with only warnings yellow) in a review copy of the workbook, with the reasons
    /// in an "Import Validation" column. Import() writes to the database only when
    /// there are no errors, all in one transaction.
    /// </summary>
    public class LegacyCohortImporter
    {
        // ---------------- results ----------------
        public class Message
        {
            public string Sheet;
            public int Row;
            public string RegistrationNo;
            public bool IsError;
            public string Text;
        }

        public class ValidationResult
        {
            public List<Message> Messages = new List<Message>();
            public string FatalError;
            public string ReviewFile;
            /// <summary>True when ReviewFile is a review copy whose old marks were removed (no errors left).</summary>
            public bool ReviewCleaned;
            public int PatientCount;
            public int VisitCount;
            public int OutcomeCount;
            public int HistoryCount;
            public int ErrorRows;
            public int WarningRows;
            public bool HasErrors { get { return FatalError != null || Messages.Any(m => m.IsError); } }
        }

        // ---------------- confirmed code lists ----------------
        // Default dosage per drug, from the "default dosage" sheet of the data clarification
        // workbook (04_ARTCohort_LegacyImport_dataclarification_Dec72026_MPK.xlsx). The legacy
        // file has no dosage column, so each drug gets the adult (age >= 15) or child (< 15)
        // default for the patient's age on the regimen date. Exception: a child on
        // TDF+3TC+EFV or TDF+3TC+DTG takes the adult doses. A dose written after the drug
        // name (EFV400) overrides the default; it must be one of the drug's doses in
        // RegimenProperties.xml (the same list as the Regimen page).
        static readonly Dictionary<string, string> AdultDose = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "ABC", "300" }, { "AZT", "300" }, { "TDF", "300" }, { "3TC", "300" }, { "FTC", "200" },
            { "ATV/r", "300/100" }, { "DTG", "50" }, { "EFV", "600" }, { "LPV/r", "200/50" }, { "NVP", "200" },
            { "d4T", "300" }, { "ddi", "300" }, { "DRV", "800" }, { "DRV/r", "800/100" }, { "ETR", "200" },
            { "ETV", "200" }, { "RAL", "400" }, { "RTV", "100" }, { "TAF", "25" }
        };

        static readonly Dictionary<string, string> ChildDose = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "ABC", "60" }, { "AZT", "60" }, { "TDF", "300" }, { "3TC", "30" }, { "FTC", "200" },
            { "ATV/r", "300/100" }, { "DTG", "10" }, { "EFV", "200" }, { "LPV/r", "40/10" }, { "NVP", "50" },
            { "d4T", "300" }, { "ddi", "300" }, { "DRV", "75" }, { "DRV/r", "600/100" }, { "ETR", "200" },
            { "ETV", "25" }, { "RAL", "25" }, { "RTV", "25" }, { "TAF", "25" }
        };

        // Children on these regimens take the adult doses (sheet "Exception").
        static readonly string[][] ChildAdultDoseRegimens =
        {
            new[] { "TDF", "3TC", "EFV" },
            new[] { "TDF", "3TC", "DTG" }
        };
        const int ChildAgeLimit = 15;

        static readonly Dictionary<string, int> RiskCodes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "SW", 4 }, { "Sex work (SW)", 4 }, { "Sex Worker (SW)", 4 },
            { "PWID", 8 }, { "IDU", 8 }, { "Injection drug use (IDU)", 8 }, { "People who inject drugs (PWID)", 8 },
            { "MSM", 1 }, { "Men sex with men (MSM)", 1 },
            { "TGW", 2 }, { "Trans-Gender Woman (TGW)", 2 }, { "Transgender women (TGW)", 2 },
            { "Partner of PLHIV", 32 },
            { "Other", 16 }, { "Others", 16 }
        };

        static readonly Dictionary<string, int> OutcomeCodes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "Died", 1 }, { "Death", 1 },
            { "Loss to follow up", 2 }, { "Lost to follow up", 2 }, { "LTFU", 2 }, { "LFU", 2 },
            { "Transfer out", 3 }, { "Transferred out", 3 }
        };

        static readonly Dictionary<string, int> SubReasonCodes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "drug out of stock", 5 }, { "out of stock", 5 },
            { "toxicity or side effects", 1 }, { "toxicity", 1 },
            { "others", 6 }, { "other", 6 }
        };

        static readonly Dictionary<string, int> SwitchReasonCodes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "virological failure", 9 }, { "virology", 9 }
        };

        static readonly Dictionary<string, int> AdherenceCodes = new Dictionary<string, int>
        {
            { ">95%", 1 }, { "80-95%", 2 }, { "<80%", 3 }
        };

        // Pre ART visits: ArtLine = 5, the value the Regimen page saves when "Pre ART" is
        // ticked (AdultRegimenDialog cbPreArt Tag="5"), with no regimen (no drugs/dosage).
        const int LINE_PRE_ART = 5;
        // Saved as the weight of every visit when the Weight cell is blank.
        const decimal WEIGHT_UNKNOWN = 999;

        // ---------------- parsed rows ----------------
        class Regimen
        {
            public List<string> Drugs = new List<string>();
            public List<string> Doses = new List<string>();
            public string Combined { get { return string.Join("+", Drugs); } }
            public string Dosage { get { return Drugs.Count == 0 ? "" : string.Join("+", Doses) + " mg"; } }
        }

        class PatientRow
        {
            public int Row;
            public string RegNo;
            public bool Valid = true;
            public PatientModel Patient;
            public List<ArtHistoryModel> Histories = new List<ArtHistoryModel>();
            public DateTime? Enrollment, ArtStart, CptDate, TbScreenDate, TptStart, TbTxStart,
                SubDate, SwitchDate, OutcomeDate;
            public bool TransferIn, IsOld, PregnancyNote, TptTypeGiven;
            public Regimen Initial, SubRegimen, SwitchRegimen;
            public bool InitialIsPreArt;
            public int SubReason, SwitchReason, Outcome, WhoStage, TbScreenStatus, TptType = GlobalVars.TPT_3HP;
            public decimal? Weight;
            public string TptEligible, OutcomeFacility, TbClinic;
            public List<VisitRow> Visits = new List<VisitRow>();
        }

        class VisitRow
        {
            public int Row;
            public string RegNo;
            public DateTime VisitDt;
            public DateTime NextVisitDt;
            public int TbStatus, Adherence, Outcome;
            public int? VL, VLResult;
        }

        // ---------------- state ----------------
        readonly string fileName;
        readonly ValidationResult result = new ValidationResult();
        readonly List<PatientRow> patients = new List<PatientRow>();
        readonly List<VisitModel> newVisits = new List<VisitModel>();
        readonly List<OutcomeModel> newOutcomes = new List<OutcomeModel>();
        readonly Dictionary<int, List<string>> patientNotes = new Dictionary<int, List<string>>();
        readonly Dictionary<int, List<string>> visitNotes = new Dictionary<int, List<string>>();
        readonly HashSet<int> patientErrorRows = new HashSet<int>();
        readonly HashSet<int> visitErrorRows = new HashSet<int>();

        public LegacyCohortImporter(string fileName)
        {
            this.fileName = fileName;
        }

        // =====================================================================
        // Validation
        // =====================================================================
        public ValidationResult Validate()
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            ExcelPackage pack;
            try
            {
                // FileShare.ReadWrite so the file can stay open in Excel.
                using (var fs = new FileStream(fileName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    pack = new ExcelPackage(fs);
            }
            catch (Exception ex)
            {
                result.FatalError = "Cannot open the file: " + ex.Message;
                return result;
            }

            using (pack)
            {
                // Sheet names are not read: the first sheet is Patients, the second is Visits.
                var sheets = pack.Workbook.Worksheets.ToList();
                if (sheets.Count < 2)
                {
                    result.FatalError = "The workbook must have at least two sheets: the first for patients and the second for visits.";
                    return result;
                }
                var ps = sheets[0];
                var vs = sheets[1];

                var pc = new Columns(ps, PatientColumnCount);
                var vc = new Columns(vs, VisitColumnCount);

                // Only the columns the import uses are counted: Patients A-AR, Visits A-K.
                // Every one of them needs a header in row 2, and the last one must be in
                // place (an inserted or deleted column moves it). Later columns are ignored.
                var countErrors = new List<string>();
                CheckColumns(pc, "First sheet (patients, \"" + ps.Name + "\")", "AR", PatientLastHeader, countErrors);
                CheckColumns(vc, "Second sheet (visits, \"" + vs.Name + "\")", "K", VisitLastHeader, countErrors);
                if (countErrors.Count > 0)
                {
                    result.FatalError = "The file does not have the expected columns. Nothing was checked or imported.\n\n" +
                        string.Join("\n", countErrors);
                    return result;
                }
                var missing = pc.Missing(PatientRequiredColumns).Select(c => "Patients: " + c)
                    .Concat(vc.Missing(VisitRequiredColumns).Select(c => "Visits: " + c)).ToList();
                if (missing.Count > 0)
                {
                    result.FatalError = "These columns were not found in row 2:\n" + string.Join("\n", missing);
                    return result;
                }

                ARTRegimenHelper.loadRegimenPropertiesFile();
                ReadPatients(ps, pc);
                ReadVisits(vs, vc);
                BuildRecords();

                result.PatientCount = patients.Count(p => p.Valid);
                result.VisitCount = newVisits.Count;
                result.OutcomeCount = newOutcomes.Count;
                result.HistoryCount = patients.Where(p => p.Valid).Sum(p => p.Histories.Count);
                result.ErrorRows = patientErrorRows.Count + visitErrorRows.Count;
                result.WarningRows = result.Messages.Where(m => !m.IsError)
                    .Select(m => m.Sheet + m.Row).Distinct()
                    .Count(k => !result.Messages.Any(m => m.IsError && m.Sheet + m.Row == k));

                // A review copy (from an earlier run) is updated in place. With errors it is
                // re-marked; without errors its old marks, column and sheet are removed.
                bool isReviewCopy = pack.Workbook.Worksheets["Import Validation"] != null
                    || pc.HasReviewColumn || vc.HasReviewColumn;
                if (result.HasErrors)
                    WriteReviewFile(pack, ps, pc, vs, vc, false);
                else if (isReviewCopy)
                    WriteReviewFile(pack, ps, pc, vs, vc, true);
            }
            return result;
        }

        // Columns used by the import (headers in row 2), as in the confirmed sample file
        // docs/ART Cohort Data_SSR1.4 upd.xlsx: Patients A-AR (44, ending with Pregnancy),
        // Visits A-K (11, ending with Outcome). Columns after these are not imported.
        const int PatientColumnCount = 44;
        const int VisitColumnCount = 11;
        const string PatientLastHeader = "Pregnancy";
        const string VisitLastHeader = "Outcome";

        // ---------------- import template ----------------
        // Row 2 headers of the columns the import reads (Patients A-AR, Visits A-K), as
        // in the confirmed sample file. The template download writes exactly these.
        static readonly string[] PatientTemplateHeaders =
        {
            "Sr.No", "Reported Quarter", "SSR Name", "State/region", "Township", "Service Delivery point",
            "Enrollment date\n(DD-MM-YYYY)", "Transfer in", "Transfer in date\n(DD-MM-YYYY)", "Transferred in clinic name",
            "Registration number", "Name", "D.O.B \n(DD-MM-YYYY)", "Age (Year)  if D.O.B is not applicable", "Sex",
            "Disability", "IDP", "Risk Category", "Patient Address", "Patient Phone", "Status at start of ART_(New/Old)",
            "ART Start Date \n(DD-MM-YYYY)", "Initial ART Regimen", "WHO Clinical Stage", "Weight (in kg)", "CD 4",
            "CPT starting date\n(DD-MM-YYYY)", "TB screening date\n(DD-MM-YYYY)", "TB screening result",
            "TPT (eligible/ not eligible)", "TPT Type", "TPT starting date\n(DD-MM-YYYY)",
            "TB Treatment starting date\n(DD-MM-YYYY)", "TB Clinic name", "Substituted within 1st line drugs_Date",
            "Reason for substituted within 1st line drugs", "substituted within 1st line drugs_Regimen",
            "Switched to 2nd line_Date\n(DD-MM-YYYY)", "Reason for Switched to 2nd line", "Switched to 2nd line_Regimen",
            "End of follow up Type", "End of follow up_Date\n(DD-MM-YYYY)", "Transfer out facility", "Pregnancy"
        };

        static readonly string[] VisitTemplateHeaders =
        {
            "Registration number", "Reported Quarter", "Quarter", "Reporting Period", "Visit date \n(DD-MM-YYYY)",
            "TB status", "ART_Adherence", "Viral load", "Viral load result", "Next visit date\n(DD-MM-YYYY)", "Outcome"
        };

        /// <summary>
        /// Writes an empty import template: a Patients sheet (columns A-AR) and a Visits
        /// sheet (columns A-K) with the headers in row 2, data from row 3, date formats
        /// and dropdowns with the values the import accepts.
        /// </summary>
        public static void WriteTemplate(string path)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            const int rows = 2000;   // rows prepared with formats / dropdowns
            using (var pack = new ExcelPackage())
            {
                var ps = TemplateSheet(pack, "Patients", PatientTemplateHeaders, rows,
                    "One patient per row from row 3. Keep the row 2 headers (A-AR) as they are. " +
                    "Type dates as DD-MM-YYYY (e.g. 15-03-2024); a year only (e.g. 2019) is read as 1 June.");
                var vs = TemplateSheet(pack, "Visits", VisitTemplateHeaders, rows,
                    "One visit per row from row 3; Registration number as on the Patients sheet. " +
                    "Keep the row 2 headers (A-K). Leave Next visit date blank when there is an Outcome.");

                var yesNo = new[] { "Yes", "No" };
                var outcomes = new[] { "Died", "Loss to follow up", "Transfer out" };
                TemplateList(ps, PatientTemplateHeaders, "Transfer in", rows, yesNo);
                TemplateList(ps, PatientTemplateHeaders, "Sex", rows, new[] { "Male", "Female" });
                TemplateList(ps, PatientTemplateHeaders, "Disability", rows, yesNo);
                TemplateList(ps, PatientTemplateHeaders, "IDP", rows, yesNo);
                TemplateList(ps, PatientTemplateHeaders, "Risk Category", rows, new[] { "MSM", "TGW", "SW", "PWID", "Partner of PLHIV", "Other" });
                TemplateList(ps, PatientTemplateHeaders, "Status at start of ART_(New/Old)", rows, new[] { "New", "Old" });
                TemplateList(ps, PatientTemplateHeaders, "WHO Clinical Stage", rows, new[] { "stage 1", "stage 2", "stage 3", "stage 4" });
                TemplateList(ps, PatientTemplateHeaders, "TB screening result", rows, new[] { "Positive", "Negative" });
                TemplateList(ps, PatientTemplateHeaders, "TPT (eligible/ not eligible)", rows, new[] { "eligible", "not eligible" });
                if (GlobalVars.TptTypeDict.Count > 0)
                    TemplateList(ps, PatientTemplateHeaders, "TPT Type", rows, GlobalVars.TptTypeDict.Values.ToArray());
                TemplateList(ps, PatientTemplateHeaders, "Reason for substituted within 1st line drugs", rows, new[] { "drug out of stock", "toxicity or side effects", "others" });
                TemplateList(ps, PatientTemplateHeaders, "Reason for Switched to 2nd line", rows, new[] { "virological failure" });
                TemplateList(ps, PatientTemplateHeaders, "End of follow up Type", rows, outcomes.Concat(new[] { "Missed" }).ToArray());
                TemplateList(ps, PatientTemplateHeaders, "Pregnancy", rows, yesNo);

                TemplateList(vs, VisitTemplateHeaders, "TB status", rows, new[] { "Positive", "Negative" });
                TemplateList(vs, VisitTemplateHeaders, "ART_Adherence", rows, AdherenceCodes.Keys.ToArray());
                TemplateList(vs, VisitTemplateHeaders, "Outcome", rows, outcomes);
                TemplateList(vs, VisitTemplateHeaders, "Viral load", rows, yesNo);
                // A whole number can also be typed (the warning lets it through).
                TemplateList(vs, VisitTemplateHeaders, "Viral load result", rows, new[] { "TND", "Invalid", "Not Detected" });

                pack.SaveAs(new FileInfo(path));
            }
        }

        static ExcelWorksheet TemplateSheet(ExcelPackage pack, string name, string[] headers, int rows, string note)
        {
            var ws = pack.Workbook.Worksheets.Add(name);
            ws.Cells[1, 1].Value = note;
            ws.Cells[1, 1].Style.Font.Italic = true;
            for (int c = 1; c <= headers.Length; c++)
            {
                ws.Cells[2, c].Value = headers[c - 1];
                ws.Column(c).Width = 18;
                // Every column is text, so values are kept exactly as typed: dates as
                // DD-MM-YYYY whatever the PC's date settings, a year only (2019) stays a year
                // instead of turning into a 1905 date, and codes such as "80-95%" stay text.
                // Dates pasted from another sheet arrive as date numbers, which are read too.
                ws.Cells[3, c, rows + 2, c].Style.Numberformat.Format = "@";
            }
            using (var h = ws.Cells[2, 1, 2, headers.Length])
            {
                h.Style.Font.Bold = true;
                h.Style.WrapText = true;
                h.Style.VerticalAlignment = ExcelVerticalAlignment.Top;
                h.Style.Fill.PatternType = ExcelFillStyle.Solid;
                h.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(255, 221, 235, 247));
                h.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
            }
            ws.Row(2).Height = 45;
            ws.View.FreezePanes(3, 1);
            return ws;
        }

        /// <summary>Dropdown with the accepted values; other text is allowed after a warning.</summary>
        static void TemplateList(ExcelWorksheet ws, string[] headers, string header, int rows, string[] values)
        {
            int col = Array.FindIndex(headers, h => h.StartsWith(header, StringComparison.OrdinalIgnoreCase)) + 1;
            if (col == 0) return;
            var dv = ws.DataValidations.AddListValidation(ws.Cells[3, col, rows + 2, col].Address);
            foreach (var v in values) dv.Formula.Values.Add(v);
            dv.AllowBlank = true;
            dv.ShowErrorMessage = true;
            dv.ErrorStyle = OfficeOpenXml.DataValidation.ExcelDataValidationWarningStyle.warning;
            dv.ErrorTitle = header;
            dv.Error = "Not in the list: " + string.Join(", ", values);
        }

        static void CheckColumns(Columns c, string sheet, string lastLetter, string lastHeader, List<string> errors)
        {
            if (c.UsedFilled < c.UsedColumns)
                errors.Add(sheet + " has " + c.UsedFilled + " of the " + c.UsedColumns + " columns A-" + lastLetter +
                    "; every column up to " + lastLetter + " needs a header in row 2.");
            else if (!c.HeaderIs(c.UsedColumns, lastHeader))
                errors.Add(sheet + ": column " + lastLetter + " should be \"" + lastHeader + "\" but is \"" + c.Header(c.UsedColumns) +
                    "\". A column may have been inserted or deleted before " + lastLetter + ".");
        }

        static readonly string[] PatientRequiredColumns =
        {
            "Enrollment date", "Transfer in", "Transfer in date", "Transferred in clinic name",
            "Registration number", "Name", "D.O.B", "Age (Year)", "Sex", "Disability", "IDP", "Risk Category",
            "Patient Address", "Status at start of ART_(New/Old)", "ART Start Date", "Initial ART Regimen",
            "WHO Clinical Stage", "Weight (in kg)", "CD 4", "CPT starting date", "TB screening date",
            "TB screening result", "TPT (eligible/ not eligible)", "TPT starting date",
            "TB Treatment starting date", "Substituted within 1st line drugs_Date",
            "Reason for substituted within 1st line drugs", "substituted within 1st line drugs_Regimen",
            "Switched to 2nd line_Date", "Reason for Switched to 2nd line", "Switched to 2nd line_Regimen",
            "End of follow up Type", "End of follow up_Date", "Transfer out facility"
        };

        static readonly string[] VisitRequiredColumns =
        {
            "Registration number", "Visit date", "TB status", "ART_Adherence", "Viral load result",
            "Next visit date", "Outcome"
        };

        void ReadPatients(ExcelWorksheet ws, Columns c)
        {
            var db = LocalDb.Instance.db;
            var seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var siteName = ConfigurationModel.getCurrentSiteName();
            int last = ws.Dimension == null ? 0 : ws.Dimension.End.Row;

            for (int r = 3; r <= last; r++)
            {
                Func<string, string> T = name => c.Text(r, name);
                // Skip rows with no patient data (a serial number or name alone is not a patient).
                if (T("Registration number") == "" && T("Sex") == "" && T("Age (Year)") == "" && T("D.O.B") == "" && T("Enrollment date") == "")
                    continue;

                var p = new PatientRow { Row = r, RegNo = T("Registration number") };
                var pt = new PatientModel
                {
                    SiteName = siteName,
                    creator = GlobalVars.UserID,
                    date_created = DateTime.Now,
                    Visits = new List<VisitModel>(),
                    Outcomes = new List<OutcomeModel>()
                };
                p.Patient = pt;
                Action<string> Err = text => AddPatient(p, true, text);
                Action<string> Warn = text => AddPatient(p, false, text);

                //Service Delivery Point
                pt.ServiceDeliveryPoint = T("Service Delivery point");

                //Service Delivery Township
                pt.ServiceDeliveryTowhship = T("Township");

                // Registration number
                if (p.RegNo == "" || p.RegNo.IndexOf("waiting", StringComparison.OrdinalIgnoreCase) >= 0)
                    Err("Registration number is missing (\"" + p.RegNo + "\").");
                else if (seen.ContainsKey(p.RegNo))
                    Err("Registration number is duplicated (also row " + seen[p.RegNo] + ").");
                else
                {
                    seen[p.RegNo] = r;
                    var regNo = p.RegNo;
                    if (db.Table<PatientModel>().FirstOrDefault(x => x.ArtId == regNo) != null)
                        Err("Registration number already exists in the database.");
                }
                pt.ArtId = p.RegNo;

                // Name
                pt.Name = T("Name");
                if (pt.Name == "") Err("Name is required.");

                // DOB: the D.O.B column if filled, otherwise current date - Age, otherwise an error.
                bool dobKnown = false;
                if (T("D.O.B") != "")
                {
                    var dob = DateCell(c, r, "D.O.B", "D.O.B", Err);
                    if (dob != null)
                    {
                        if (dob.Value > DateTime.Today || dob.Value < DateTime.Today.AddYears(-120))
                            Err("D.O.B (" + D(dob) + ") is not a valid date of birth.");
                        else
                        { pt.DOB = dob.Value; dobKnown = true; }
                    }
                }
                else if (T("Age (Year)") != "")
                {
                    int age;
                    if (!int.TryParse(T("Age (Year)"), out age) || age <= 0 || age > 120)
                        Err("Age must be a whole number (\"" + T("Age (Year)") + "\").");
                    else
                    { pt.DOB = DateTime.Today.AddYears(-age); dobKnown = true; }
                }
                else
                    Err("D.O.B and Age are both blank: one of them is required.");

                // Sex
                var sex = T("Sex").ToLowerInvariant();
                if (sex == "male" || sex == "m") pt.Gender = 1;
                else if (sex == "female" || sex == "f") pt.Gender = 2;
                else Err("Sex must be Male or Female (\"" + T("Sex") + "\").");

                pt.Disability = YesNo(T("Disability"), "Disability", Err);
                pt.InternallyDisplaced = YesNo(T("IDP"), "IDP", Err);

                // Risk category
                int risk;
                if (T("Risk Category") == "") Err("Risk Category is required.");
                else if (RiskCodes.TryGetValue(T("Risk Category"), out risk)) pt.RiskFactor = risk;
                else Err("Risk Category \"" + T("Risk Category") + "\" is not in the code list.");

                pt.Address = T("Patient Address");
                pt.PatientPhoneNo = c.Has("Patient Phone") ? T("Patient Phone") : null;

                // Enrollment date
                p.Enrollment = DateCell(c, r, "Enrollment date", "Enrollment date", Err);
                if (p.Enrollment == null && T("Enrollment date") == "") Err("Enrollment date is required.");

                // Transfer in and status at start of ART
                var tin = T("Transfer in").ToLowerInvariant();
                if (tin != "" && tin != "yes" && tin != "no") Err("Transfer in must be Yes or No (\"" + T("Transfer in") + "\").");
                p.TransferIn = tin == "yes";
                // Status is only read for transfer-in patients; otherwise it is ignored
                // and the patient is treated as New.
                var status = "new";
                if (p.TransferIn)
                {
                    status = T("Status at start of ART_(New/Old)").ToLowerInvariant();
                    if (status != "new" && status != "old") Err("Status at start of ART must be New or Old when Transfer in = Yes (\"" + T("Status at start of ART_(New/Old)") + "\").");
                }
                p.IsOld = status == "old";

                if (p.TransferIn)
                {
                    pt.EntryPoint = p.IsOld ? GlobalVars.ART_TIN : GlobalVars.PRE_ART_TIN;
                    // Transfer-in date and enrollment date are the same day: a blank transfer-in
                    // date or a different date is an error.
                    pt.TransferInDt = DateCell(c, r, "Transfer in date", "Transfer in date", Err);
                    if (pt.TransferInDt == null && T("Transfer in date") == "")
                        Err("Transfer in date is required when Transfer in = Yes (it must be the enrollment date).");
                    else if (pt.TransferInDt != null && p.Enrollment != null && pt.TransferInDt.Value != p.Enrollment.Value)
                        Err("Transfer in date (" + D(pt.TransferInDt) + ") is not the enrollment date (" + D(p.Enrollment) + "): they must be the same.");
                    // Transferred-in clinic name: "NA" when blank.
                    var prevClinic = T("Transferred in clinic name");
                    pt.NameOfPrevClinic = prevClinic == "" ? "NA" : prevClinic;
                }
                if (p.IsOld && p.TransferIn)
                {
                    pt.ArtBefore = true;
                    pt.ArtHistoryType = 2;  // Earlier ART
                }

                // ART start date (checked for transfer-in patients only):
                // Old -> ART start <= enrollment; New -> enrollment <= ART start
                p.ArtStart = DateCell(c, r, "ART Start Date", "ART Start Date", Err);
                pt.ArtStartDt = p.ArtStart;
                if (p.TransferIn && p.ArtStart != null && p.Enrollment != null)
                {
                    if (p.IsOld && p.ArtStart.Value > p.Enrollment.Value)
                        Err("Transfer-in: ART start date (" + D(p.ArtStart) + ") is after the enrollment date (" + D(p.Enrollment) + ").");
                    if (status == "new" && p.ArtStart.Value < p.Enrollment.Value)
                        Err("New patient: ART start date (" + D(p.ArtStart) + ") is before the enrollment date (" + D(p.Enrollment) + ").");
                }

                // Initial regimen
                var initial = T("Initial ART Regimen");
                p.InitialIsPreArt = IsPreArt(initial);
                if (!p.InitialIsPreArt && !IsUnknown(initial))
                    p.Initial = ParseRegimen(initial, "Initial ART Regimen", dobKnown ? pt.DOB : (DateTime?)null, p.ArtStart ?? p.Enrollment, Err);
                if (p.Initial != null)
                    pt.ArtStartRegimen = p.Initial.Combined;
                if (p.Initial != null && p.ArtStart == null)
                    Err("ART Start Date is required when an initial regimen is given.");

                // WHO stage
                var who = T("WHO Clinical Stage");
                if (who != "")
                {
                    var m = Regex.Match(who, @"^(?:who\s*)?stage\s*([1-4])$", RegexOptions.IgnoreCase);
                    if (m.Success) p.WhoStage = int.Parse(m.Groups[1].Value);
                    else Err("WHO Clinical Stage must be stage 1-4 (\"" + who + "\").");
                }

                // Weight: a number in kg (whole or decimal, e.g. 45 or 45.5) or blank.
                // Blank is saved as 999 (weight not known).
                // "-", "UK", units ("45kg"), commas or any other text is an error.
                var weight = T("Weight (in kg)");
                if (weight == "") p.Weight = WEIGHT_UNKNOWN;
                else
                {
                    decimal w;
                    if (!Regex.IsMatch(weight, @"^\d+(\.\d+)?$")
                        || !decimal.TryParse(weight, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out w))
                        Err("Weight must be a number in kg, e.g. 45 or 45.5 (\"" + weight + "\").");
                    else if (w <= 0 || w >= 300)
                        Err("Weight must be more than 0 and less than 300 kg (\"" + weight + "\").");
                    else p.Weight = w;
                }

                // CD4
                // Whole number or blank (blank = no result); "UK", "-" or any other text is an error.
                var cd4 = T("CD 4");
                int cd4Value;
                if (cd4 == "") { }
                else if (Regex.IsMatch(cd4, @"^\d+$") && int.TryParse(cd4, out cd4Value)) pt.BaselineCd4Result = cd4Value;
                else Err("CD4 must be a whole number or blank (\"" + cd4 + "\").");

                p.CptDate = DateCell(c, r, "CPT starting date", "CPT starting date", Err);
                p.TbScreenDate = DateCell(c, r, "TB screening date", "TB screening date", Err);

                // TB screening result: Positive / Koch's lungs -> TB, Negative -> No TB, blank -> Not Done
                var tb = T("TB screening result").ToLowerInvariant();
                if (tb == "") p.TbScreenStatus = GlobalVars.TB_NAD;
                else if (tb == "negative") p.TbScreenStatus = GlobalVars.TB_NoTB;
                else if (tb == "positive" || tb.StartsWith("koch")) p.TbScreenStatus = GlobalVars.TB_TB;
                else Err("TB screening result must be Positive or Negative (\"" + T("TB screening result") + "\").");

                // TPT
                p.TptEligible = T("TPT (eligible/ not eligible)").ToLowerInvariant();
                if (p.TptEligible != "" && p.TptEligible != "eligible" && p.TptEligible != "not eligible")
                    Err("TPT must be eligible or not eligible (\"" + T("TPT (eligible/ not eligible)") + "\").");
                p.TptStart = DateCell(c, r, "TPT starting date", "TPT starting date", Err);
                if (c.Has("TPT Type") && T("TPT Type") != "")
                {
                    var type = GlobalVars.TptTypeDict.FirstOrDefault(kv => string.Equals(kv.Value, T("TPT Type"), StringComparison.OrdinalIgnoreCase));
                    if (type.Value != null) { p.TptType = type.Key; p.TptTypeGiven = true; }
                    else Err("TPT Type \"" + T("TPT Type") + "\" is not in the app list (" + string.Join(", ", GlobalVars.TptTypeDict.Values) + ").");
                }
                if (p.TptStart != null && p.TptEligible == "not eligible")
                    Warn("TPT is not eligible but a TPT starting date is given.");
                // TPT eligible with a starting date needs the TPT Type.
                if (p.TptStart != null && p.TptEligible == "eligible" && (!c.Has("TPT Type") || T("TPT Type") == ""))
                    Err("TPT Type is required when TPT is eligible and a TPT starting date is given.");

                // TB treatment: only when screening is Positive and a date is present.
                // Negative + date, or Positive without a date: error.
                p.TbTxStart = DateCell(c, r, "TB Treatment starting date", "TB Treatment starting date", Err);
                if (p.TbTxStart != null && p.TbScreenStatus == GlobalVars.TB_NoTB)
                    Err("TB screening result is Negative but a TB treatment starting date is given.");
                else if (p.TbTxStart != null && p.TbScreenStatus != GlobalVars.TB_TB)
                {
                    Warn("TB treatment date given but TB screening is not Positive: TB treatment not imported.");
                    p.TbTxStart = null;
                }
                else if (p.TbTxStart == null && p.TbScreenStatus == GlobalVars.TB_TB)
                    Err("TB screening result is Positive but there is no TB treatment starting date.");
                p.TbClinic = c.Has("TB Clinic name") ? T("TB Clinic name") : "";

                // Substitution within 1st line
                var subRegimen = T("substituted within 1st line drugs_Regimen");
                var subReason = T("Reason for substituted within 1st line drugs");
                p.SubDate = DateCell(c, r, "Substituted within 1st line drugs_Date", "Substitution date", Err);
                if (IsPreArt(subRegimen))
                {
                    Warn("Substituted regimen is \"Pre ART\": no substitution imported.");
                }
                else if (subRegimen != "" || subReason != "" || p.SubDate != null)
                {
                    if (p.SubDate == null) Err("Substitution date is required when a substitution regimen or reason is given.");
                    if (subRegimen == "") Err("Substituted regimen is required when a substitution date or reason is given.");
                    else p.SubRegimen = ParseRegimen(subRegimen, "Substituted regimen", dobKnown ? pt.DOB : (DateTime?)null, p.SubDate, Err);
                    if (subReason != "" && !SubReasonCodes.TryGetValue(subReason, out p.SubReason))
                        Err("Reason for substitution \"" + subReason + "\" is not in the code list.");
                }

                // Switch to 2nd line
                var swRegimen = T("Switched to 2nd line_Regimen");
                var swReason = T("Reason for Switched to 2nd line");
                p.SwitchDate = DateCell(c, r, "Switched to 2nd line_Date", "Switch date", Err);
                if (swRegimen != "" || swReason != "" || p.SwitchDate != null)
                {
                    if (p.SwitchDate == null) Err("Switch date is required when a 2nd line regimen or reason is given.");
                    if (swRegimen == "") Err("2nd line regimen is required when a switch date or reason is given.");
                    else p.SwitchRegimen = ParseRegimen(swRegimen, "2nd line regimen", dobKnown ? pt.DOB : (DateTime?)null, p.SwitchDate, Err);
                    if (swReason != "" && !SwitchReasonCodes.TryGetValue(swReason, out p.SwitchReason))
                        Err("Reason for switch \"" + swReason + "\" is not in the code list.");
                }
                if (p.SubDate != null && p.SwitchDate != null && p.SwitchDate < p.SubDate)
                    Err("Switch date is before the substitution date.");
                if (p.SubDate != null && p.ArtStart != null && p.SubDate < p.ArtStart)
                    Err("Substitution date is before the ART start date.");
                if (p.SwitchDate != null && p.ArtStart != null && p.SwitchDate < p.ArtStart)
                    Err("Switch date is before the ART start date.");

                // End of follow up
                var eof = T("End of follow up Type");
                if (eof != "" && !eof.Equals("Missed", StringComparison.OrdinalIgnoreCase))
                {
                    if (!OutcomeCodes.TryGetValue(eof, out p.Outcome))
                        Err("End of follow up Type \"" + eof + "\" is not in the code list.");
                    p.OutcomeDate = DateCell(c, r, "End of follow up_Date", "End of follow up date", Err);
                    if (p.OutcomeDate == null && T("End of follow up_Date") == "")
                        Err("End of follow up date is required for " + eof + ".");
                }
                p.OutcomeFacility = T("Transfer out facility");

                // Pregnancy (free text) -> first visit
                var preg = T("Pregnancy");
                if (preg != "" && !preg.Equals("No", StringComparison.OrdinalIgnoreCase))
                {
                    if (pt.Gender == 1) Err("Pregnancy is recorded for a male patient.");
                    else if (pt.Gender == 2 && dobKnown)
                    {
                        // Age on the enrollment date (today if there is none): under 15 or over 50 is checked.
                        var at = (p.Enrollment ?? DateTime.Today).Date;
                        int age = at.Year - pt.DOB.Year;
                        if (pt.DOB.Date > at.AddYears(-age)) age--;
                        if (age < 15 || age > 50)
                            Err("Pregnancy is recorded but the patient is " + age + " years old: please check the age.");
                    }
                    p.PregnancyNote = true;
                }

                patients.Add(p);
            }
        }

        void ReadVisits(ExcelWorksheet ws, Columns c)
        {
            var byReg = patients.Where(p => p.RegNo != "")
                .GroupBy(p => p.RegNo, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
            int last = ws.Dimension == null ? 0 : ws.Dimension.End.Row;

            for (int r = 3; r <= last; r++)
            {
                Func<string, string> T = name => c.Text(r, name);
                var reg = T("Registration number");
                if (reg == "" && T("Visit date") == "") continue;

                var v = new VisitRow { Row = r, RegNo = reg };
                Action<string> Err = text => AddVisit(v, true, text);

                PatientRow p;
                if (reg == "") { Err("Registration number is missing."); p = null; }
                else if (!byReg.TryGetValue(reg, out p)) Err("Registration number is not on the Patients sheet.");

                var vd = DateCell(c, r, "Visit date", "Visit date", Err);
                if (vd == null && T("Visit date") == "") Err("Visit date is required.");
                if (vd != null) v.VisitDt = vd.Value;

                // A visit with an Outcome has no next visit: the next visit date is left
                // blank (default date, which the app treats as empty) and not checked.
                if (T("Outcome") == "")
                {
                    var nd = DateCell(c, r, "Next visit date", "Next visit date", Err);
                    if (nd == null && T("Next visit date") == "") Err("Next visit date is required.");
                    if (vd != null && nd != null && nd.Value <= vd.Value)
                        Err("Next visit date (" + D(nd) + ") is not after the visit date (" + D(vd) + ").");
                    if (nd != null) v.NextVisitDt = nd.Value;
                }

                // TB status: Positive -> TB, Negative / No -> No TB, blank -> Not Done
                var tb = T("TB status").ToLowerInvariant();
                if (tb == "") v.TbStatus = GlobalVars.TB_NAD;
                else if (tb == "negative" || tb == "no") v.TbStatus = GlobalVars.TB_NoTB;
                else if (tb == "positive") v.TbStatus = GlobalVars.TB_TB;
                else Err("TB status must be Positive, Negative or No (\"" + T("TB status") + "\").");

                // Adherence
                var ad = T("ART_Adherence").Replace(" ", "");
                if (ad != "" && !AdherenceCodes.TryGetValue(ad, out v.Adherence))
                    Err("ART_Adherence must be >95%, 80-95% or <80% (\"" + T("ART_Adherence") + "\").");

                // Viral load (Yes / No, any case) and its result:
                //   Yes      -> a result is required (whole number, TND, Not Detected or Invalid)
                //   No/blank -> the result must be blank
                var vlTaken = T("Viral load").ToLowerInvariant();
                var vlResult = T("Viral load result");
                if (vlTaken != "" && vlTaken != "yes" && vlTaken != "no")
                    Err("Viral load must be Yes or No (\"" + T("Viral load") + "\").");
                else if (vlTaken == "yes" && IsBlank(vlResult))
                    Err("Viral load is Yes but the Viral load result is blank.");
                else if (vlTaken != "yes" && !IsBlank(vlResult))
                    Err("Viral load result is given but Viral load is " + (vlTaken == "" ? "blank" : "No") + ": it must be Yes, or leave the result blank.");
                else
                    ParseViralLoad(vlResult, v, Err);

                // Outcome on the visit
                var oc = T("Outcome");
                if (oc != "" && !OutcomeCodes.TryGetValue(oc, out v.Outcome))
                    Err("Outcome \"" + oc + "\" is not in the code list.");

                if (p != null)
                {
                    if (vd != null && p.Visits.Any(x => x.VisitDt == vd.Value))
                        Err("Duplicate visit date " + D(vd) + " for this patient (also row " + p.Visits.First(x => x.VisitDt == vd.Value).Row + ").");
                    else if (vd != null)
                    {
                        // Visits of a patient must be listed in date order (each row after the previous one).
                        var before = p.Visits.LastOrDefault(x => x.VisitDt != default(DateTime));
                        if (before != null && vd.Value < before.VisitDt)
                            Err("Visit date " + D(vd) + " is before the previous visit of this patient (" + D(before.VisitDt) +
                                ", row " + before.Row + "): visits must be in date order.");
                    }
                    p.Visits.Add(v);
                }
            }

            // First visit date must equal the enrollment date.
            foreach (var p in patients)
            {
                var dated = p.Visits.Where(x => x.VisitDt != default(DateTime)).ToList();
                if (dated.Count == 0)
                {
                    if (p.RegNo != "") AddPatient(p, false, "Patient has no visits: imported with patient data only.");
                    continue;
                }
                var first = dated.OrderBy(x => x.VisitDt).First();
                if (p.Enrollment != null && first.VisitDt != p.Enrollment.Value)
                    AddVisit(first, true, "First visit date (" + D(first.VisitDt) + ") is not the enrollment date (" + D(p.Enrollment) + ").");

                // New patients: the last visit must be on or after the ART start date,
                // otherwise no visit records the start of ART.
                var lastVisit = dated.OrderBy(x => x.VisitDt).Last();
                if (!p.IsOld && p.ArtStart != null && lastVisit.VisitDt < p.ArtStart.Value)
                    AddPatient(p, true, "No visit on or after the ART start date (" + D(p.ArtStart) + "): the last visit is " + D(lastVisit.VisitDt) + ".");
            }
        }

        void ParseViralLoad(string text, VisitRow v, Action<string> err)
        {
            if (IsBlank(text)) return;
            // Only a whole number, TND, Invalid or Not Detected is allowed (any letter case).
            var t = Regex.Replace(text.Trim(), @"\s+", " ").ToLowerInvariant();
            if (t == "invalid") return;  // Invalid -> blank
            if (t == "tnd" || t == "not detected")
            {
                v.VLResult = 2;     // Not Detected
                return;
            }
            int vl;
            // Whole number; thousands separators allowed only in the right places (e.g. 12,345).
            if (!Regex.IsMatch(t, @"^(\d+|\d{1,3}(,\d{3})+)$") || !int.TryParse(t.Replace(",", ""), out vl))
            {
                err("Viral load result must be blank, a whole number, TND, Invalid or Not Detected (\"" + text + "\").");
                return;
            }
            v.VL = vl;
            // Visit Mapping: > 1000 -> 2 (Unsuppressed), 40-1000 -> 1 (Detected), < 40 -> 3 (Not Detected)
            //v.VLResult = vl > 1000 ? 2 : vl >= GlobalVars.UNDETECTED ? 1 : 3;
            v.VLResult = vl >= GlobalVars.UNDETECTED ? 1 : 2;
        }

        // =====================================================================
        // Build visits, outcomes and histories for patients without errors
        // =====================================================================
        void BuildRecords()
        {
            foreach (var p in patients)
            {
                if (patientErrorRows.Contains(p.Row) || p.Visits.Any(v => visitErrorRows.Contains(v.Row)))
                {
                    p.Valid = false;
                    continue;
                }
                var pt = p.Patient;
                Action<string> Warn = text => AddPatient(p, false, text);

                // Visits from the Visits sheet, in date order.
                var visits = p.Visits.OrderBy(v => v.VisitDt).Select(v =>
                {
                    var vm = new VisitModel
                    {
                        VisitDt = v.VisitDt,
                        NextVisitDt = v.NextVisitDt,
                        TBStatus = v.TbStatus,
                        ARTAdherence = v.Adherence,
                        VL = v.VL,
                        VLResult = v.VLResult ?? 0,
                        VLResultDt = v.VLResult.HasValue ? (DateTime?)v.VisitDt : null,
                        creator = GlobalVars.UserID,
                        date_created = DateTime.Now
                    };
                    return vm;
                }).ToList();

                // ---- ART regimen of each visit ----
                // The Visits sheet has no regimen; it comes from the Patients sheet dates
                // (ART start, substitution, switch). A change belongs to the visit whose period
                // covers its date: the last visit on or before the date (the first visit when
                // the date is earlier). From that visit on, the new regimen is in force:
                //   ART start    -> "Start" visit (Treatment), initial regimen, line 1
                //   substitution -> "Substitute" visit, substituted regimen, line 1
                //   switch       -> "Switch" visit, 2nd line regimen, line 2
                // Other visits continue the regimen in force (Treatment). Visits before the
                // ART start visit are Pre ART. No visit is ever added for a change.
                const int NEVER = int.MaxValue, ALWAYS = -1;
                Func<DateTime, int> covering = d =>
                {
                    int idx = 0;
                    for (int i = 0; i < visits.Count; i++) if (visits[i].VisitDt <= d) idx = i;
                    return idx;
                };

                // Transfer-in Old patients started ART elsewhere, so no visit here is a Start.
                // A substitution / switch before they came to this site (before the enrollment
                // date, or the first visit if there is none) goes into the ART history; every
                // visit here then continues the regimen in force.
                DateTime? arrival = p.Enrollment ?? (visits.Count > 0 ? visits.Min(x => x.VisitDt) : (DateTime?)null);
                bool hasSub = p.SubDate != null && p.SubRegimen != null;
                bool hasSwitch = p.SwitchDate != null && p.SwitchRegimen != null;
                bool subBefore = pt.ArtBefore && hasSub && arrival != null && p.SubDate.Value < arrival.Value;
                bool switchBefore = pt.ArtBefore && hasSwitch && arrival != null && p.SwitchDate.Value < arrival.Value;

                int startIdx = pt.ArtBefore ? ALWAYS
                    : p.ArtStart != null ? covering(p.ArtStart.Value)
                    : p.Initial != null ? ALWAYS : NEVER;   // start date unknown
                int subIdx = !hasSub ? NEVER : subBefore ? ALWAYS : covering(p.SubDate.Value);
                int switchIdx = !hasSwitch ? NEVER : switchBefore ? ALWAYS : covering(p.SwitchDate.Value);
                if (startIdx >= 0 && startIdx != NEVER && (startIdx == subIdx || startIdx == switchIdx)
                    || subIdx >= 0 && subIdx != NEVER && subIdx == switchIdx)
                    Warn("Two regimen changes fall in the same visit period: the later change is recorded on that visit.");

                for (int i = 0; i < visits.Count; i++)
                {
                    var vm = visits[i];
                    Regimen reg = p.Initial;
                    int line = 1;
                    int changeType = GlobalVars.ART_Tx;   // Start / Continue
                    bool preArt = i < startIdx && i < subIdx && i < switchIdx;

                    if (i >= switchIdx)
                    {
                        reg = p.SwitchRegimen; line = 2;
                        if (i == switchIdx) { changeType = GlobalVars.ART_SWITCH; vm.ArtReason = p.SwitchReason; }
                    }
                    else if (i >= subIdx)
                    {
                        reg = p.SubRegimen; line = 1;
                        if (i == subIdx) { changeType = GlobalVars.ART_SUB; vm.ArtReason = p.SubReason; }
                    }

                    if (preArt)
                    {
                        // No line, no regimen.
                        vm.ArtLine = LINE_PRE_ART;
                        vm.ArtChangeType = GlobalVars.ART_PRE;
                        vm.ArtDrugCount = 0;
                        vm.ArtDrugCombined = null;
                        vm.ArtDosageCombined = null;
                        continue;
                    }
                    // SetRegimen calls clearArt(), which resets line and change type, so set those after.
                    if (reg != null) SetRegimen(vm, reg);
                    vm.ArtLine = line;
                    vm.ArtChangeType = changeType;
                }
                if (visits.Any(vm => vm.ArtLine != LINE_PRE_ART && vm.ArtDrugCount == 0))
                    Warn("Initial regimen is unknown: visits on ART have no drugs recorded.");

                if (visits.Count > 0)
                {
                    var first = visits[0];
                    // The patients sheet has one WHO stage; when given, save it on every visit.
                    if (p.WhoStage > 0)
                        foreach (var vm in visits) vm.WHOStage = p.WhoStage;
                    // The patients sheet has one weight; save it on every visit of the patient.
                    if (p.Weight.HasValue)
                        foreach (var vm in visits) vm.Weight = p.Weight.Value;
                    if (p.PregnancyNote) first.Pregnancy = true;
                    // CD4 has no date in the file: it is recorded on the first (enrollment) visit.
                    if (pt.BaselineCd4Result.HasValue)
                    {
                        pt.BaselineCd4Dt = first.VisitDt;
                        first.CD4 = pt.BaselineCd4Result;
                        first.CD4ResultDt = first.VisitDt;
                    }

                    // CPT on visits on/after the CPT starting date.
                    if (p.CptDate != null)
                        foreach (var vm in visits.Where(x => x.VisitDt >= p.CptDate.Value)) vm.CPT = true;

                    // TB screening result goes only on the visit of the TB screening date;
                    // if there is no visit on that date it is ignored. "Not eligible" and TB
                    // treatment go on that visit too, or on the first visit when there is none.
                    VisitModel screen = first;
                    if (p.TbScreenDate != null)
                    {
                        var onDate = visits.FirstOrDefault(x => x.VisitDt == p.TbScreenDate.Value);
                        if (onDate != null)
                        {
                            screen = onDate;
                            screen.TBStatus = p.TbScreenStatus;
                        }
                    }
                    // ---- TPT ----
                    // Expected TPT end (outcome) date: start + 6 months for IPT, 6H, 6H+CPT+B6,
                    // 6Lfx; + 3 months for 3HP, 3HR; + 4 months for 4R (3HP when no type is given).
                    DateTime? tptEnd = p.TptStart == null ? (DateTime?)null : TptCompletionDate(p.TptStart.Value, p.TptType);
                    bool tptOngoing = tptEnd != null && tptEnd.Value > DateTime.Today;

                    // Eligible: from the first visit on or after the TB screening date (the first
                    // visit when there is no screening date) until the TPT outcome date, or only
                    // on that first visit when no TPT is given. On each of these visits:
                    // eligible, "No sign or symptoms of TB" = Yes, "Refer to TB Center" = No.
                    int eligStart = 0;
                    if (p.TbScreenDate != null)
                    {
                        eligStart = visits.FindIndex(x => x.VisitDt >= p.TbScreenDate.Value);
                        if (eligStart < 0) eligStart = visits.Count - 1;
                    }
                    if (p.TptEligible == "eligible")
                    {
                        for (int i = eligStart; i < visits.Count; i++)
                        {
                            if (i > eligStart && (tptEnd == null || (!tptOngoing && visits[i].VisitDt > tptEnd.Value))) break;
                            var ev = visits[i];
                            ev.IPTEligible = true; ev.IPT2Years = false; ev.IPTLiverDisease = false;
                            ev.TbScreening_NoSign = true;
                            ev.ReferTB = false;
                        }
                    }
                    else if (p.TptEligible == "not eligible")
                    {
                        screen.IPTEligible = false; screen.IPT2Years = false; screen.IPTLiverDisease = true;
                    }

                    if (p.TptStart != null)
                    {
                        // TPT on every visit from the TPT starting date until the outcome date
                        // (until the last visit while TPT is still ongoing). When no visit falls
                        // in that period, on the visit whose period covers the starting date.
                        var tptVisits = visits.Where(x => x.VisitDt >= p.TptStart.Value
                            && (tptOngoing || x.VisitDt <= tptEnd.Value)).ToList();
                        if (tptVisits.Count == 0)
                            tptVisits.Add(visits.LastOrDefault(x => x.VisitDt <= p.TptStart.Value) ?? first);
                        foreach (var tv in tptVisits)
                        {
                            tv.IPTDecision = true; tv.IPT = true;
                            tv.IPTStartDt = p.TptStart;
                            tv.TptType = p.TptType;
                        }

                        // The file has no TPT outcome: with a TPT Type, TPT is recorded as completed
                        // on the outcome date, on the last TPT visit (the visit whose period covers
                        // that date). An outcome date still in the future is not recorded.
                        if (p.TptTypeGiven)
                        {
                            if (tptOngoing)
                                Warn("TPT completion date " + D(tptEnd) + " is in the future: no TPT outcome recorded.");
                            else
                            {
                                var ov = tptVisits.Last();
                                // "Completed" is 1 in the 3HP outcome list and 2 ("Complete") in the TPT list.
                                ov.IPTOutcome = p.TptType == GlobalVars.TPT_3HP ? 1 : 2;
                                ov.IPTOutcomeDt = tptEnd;
                            }
                        }
                    }
                    else if (p.TptEligible != "")
                        (p.TptEligible == "eligible" ? visits[eligStart] : screen).IPTDecision = false;
                    if (p.TbTxStart != null)
                    {
                        screen.TBStatus = GlobalVars.TB_TB;
                        screen.TbStartDt = p.TbTxStart;
                        screen.TbClinic = p.TbClinic;
                    }

                    // Latest regimen and line on the patient.
                    var lastVisit = visits.Last();
                    pt.CurrentArtLine = lastVisit.ArtLine;
                    pt.CurrentArtRegimen = lastVisit.ArtDrugCombined;
                }

                foreach (var vm in visits) vm.PatientId = 0;  // set at import
                pt.Visits = visits;

                // ART history for transfer-in Old patients: the initial regimen, plus one row
                // for each substitution / switch made before coming to this site. Each row
                // ends where the next one starts.
                if (pt.ArtBefore)
                {
                    Func<int, Regimen, DateTime?, ArtHistoryModel> history = (line, reg, start) => new ArtHistoryModel
                    {
                        ArtLine = line,
                        ArtDrug = reg != null ? reg.Combined : "Unknown",
                        ArtDosage = "",
                        ArtStartDt = start,
                        creator = GlobalVars.UserID,
                        date_created = DateTime.Now
                    };
                    p.Histories.Add(history(1, p.Initial, p.ArtStart));
                    if (subBefore) p.Histories.Add(history(1, p.SubRegimen, p.SubDate));
                    if (switchBefore) p.Histories.Add(history(2, p.SwitchRegimen, p.SwitchDate));
                    for (int h = 0; h < p.Histories.Count - 1; h++)
                        p.Histories[h].ArtEndDt = p.Histories[h + 1].ArtStartDt;
                    // The latest regimen taken elsewhere ends the day before enrollment here.
                    if (arrival != null)
                        p.Histories[p.Histories.Count - 1].ArtEndDt = arrival.Value.AddDays(-1);
                }

                // Outcome: Patients sheet first, else the Visits sheet outcome.
                if (p.Outcome > 0 && p.OutcomeDate != null)
                {
                    pt.Outcomes.Add(new OutcomeModel
                    {
                        OutcomeType = p.Outcome,
                        OutcomeDt = p.OutcomeDate,
                        OutcomeReportDt = p.OutcomeDate,
                        NewClinic = p.Outcome == GlobalVars.EOF_TransferOut ? p.OutcomeFacility : null,
                        creator = GlobalVars.UserID,
                        date_created = DateTime.Now
                    });
                    if (p.Visits.Any(v => v.Outcome > 0 && v.Outcome != p.Outcome))
                        Warn("Outcome on the Visits sheet differs from End of follow up: the Patients sheet outcome is used.");
                }
                else
                {
                    var vo = p.Visits.Where(v => v.Outcome > 0).OrderBy(v => v.VisitDt).LastOrDefault();
                    if (vo != null)
                        pt.Outcomes.Add(new OutcomeModel
                        {
                            OutcomeType = vo.Outcome,
                            OutcomeDt = vo.VisitDt,
                            OutcomeReportDt = vo.VisitDt,
                            NewClinic = vo.Outcome == GlobalVars.EOF_TransferOut ? p.OutcomeFacility : null,
                            creator = GlobalVars.UserID,
                            date_created = DateTime.Now
                        });
                }
                // Current status: only an outcome status (Died / LFU / Transferred out) is
                // stored, and only when the outcome reported date is on or after the latest
                // visit date. Otherwise it stays Unknown: Ongoing / Missing / Due for LFU are
                // calculated by the app from the latest visit's next visit date.
                // Same rule as when visits / outcomes are saved in the app (PatientModel.ApplyOutcomeStatus).
                pt.CurrentStatus = GlobalVars.STATUS_UNKNOWN;
                pt.ApplyOutcomeStatus(visits, pt.Outcomes);
                var outcome = pt.Outcomes.LastOrDefault();
                if (outcome != null && pt.CurrentStatus == outcome.OutcomeType)
                    pt.NewClinic = outcome.NewClinic;

                newVisits.AddRange(visits);
                newOutcomes.AddRange(pt.Outcomes);
            }
        }

        /// <summary>
        /// Expected TPT end date: start + 3 months for 3HP and 3HR, + 4 months for 4R,
        /// + 6 months for IPT, 6H, 6H+CPT+B6 and 6Lfx.
        /// </summary>
        static DateTime TptCompletionDate(DateTime start, int tptType)
        {
            string name;
            GlobalVars.TptTypeDict.TryGetValue(tptType, out name);
            switch ((name ?? "").ToUpperInvariant())
            {
                case "3HP":
                case "3HR": return start.AddMonths(3);
                case "4R": return start.AddMonths(4);
                default: return start.AddMonths(6);   // IPT, 6H, 6H+CPT+B6, 6Lfx
            }
        }

        static void SetRegimen(VisitModel vm, Regimen reg)
        {
            vm.clearArt();
            vm.ArtDrugCount = reg.Drugs.Count;
            vm.ArtDrugCombined = reg.Combined;
            vm.ArtDosageCombined = reg.Dosage;
            Func<int, string> drug = i => i < reg.Drugs.Count ? reg.Drugs[i] : null;
            Func<int, string> dose = i => i < reg.Doses.Count ? reg.Doses[i] : null;
            vm.ArtDrugName1 = drug(0); vm.ArtDrugDose1 = dose(0);
            vm.ArtDrugName2 = drug(1); vm.ArtDrugDose2 = dose(1);
            vm.ArtDrugName3 = drug(2); vm.ArtDrugDose3 = dose(2);
            vm.ArtDrugName4 = drug(3); vm.ArtDrugDose4 = dose(3);
            vm.ArtDrugName5 = drug(4); vm.ArtDrugDose5 = dose(4);
        }

        // =====================================================================
        // Import (only when validation found no errors)
        // =====================================================================
        public int Import()
        {
            if (result.HasErrors)
                throw new InvalidOperationException("Validation has errors; nothing was imported.");

            var db = LocalDb.Instance.db;
            int count = 0;
            var started = DateTime.Now;
            db.RunInTransaction(() =>
            {
                foreach (var p in patients.Where(x => x.Valid))
                {
                    var pt = p.Patient;
                    db.Insert(pt);
                    var id = pt.PatientId.Value;
                    foreach (var h in p.Histories)
                    {
                        h.PatientId = id;
                        db.Insert(h);
                    }
                    foreach (var vm in pt.Visits)
                    {
                        vm.PatientId = id;
                        db.Insert(vm);
                    }
                    foreach (var o in pt.Outcomes)
                    {
                        o.PatientId = id;
                        db.Insert(o);
                    }
                    count++;
                }
            });
            WriteImportLog(started);
            return count;
        }

        /// <summary>Log file of the last Import() (null if it could not be written).</summary>
        public string LogFile { get; private set; }

        const string LogFolder = "ImportLogs";
        const string LogFileName = "LegacyCohortImport_Log.xlsx";

        /// <summary>
        /// Adds this import to the Excel log ImportLogs\LegacyCohortImport_Log.xlsx in the app
        /// folder (or %LocalAppData%\ARTCare\ImportLogs if that folder is read-only):
        ///   "Imports" sheet  - one row per import: date, user, source file, database and the
        ///                      numbers of patients, visits, outcomes and ART history rows;
        ///   "Patients" sheet - one row per imported patient (import date, registration number,
        ///                      visits, outcomes, ART histories, Patients sheet row).
        /// If the log is open in Excel (locked), a new log file with the date and time in its
        /// name is written instead. A log failure never undoes the import.
        /// </summary>
        void WriteImportLog(DateTime started)
        {
            var imported = patients.Where(x => x.Valid).ToList();
            var user = GlobalVars.CurrentUser;
            var userName = user != null ? (user.DisplayName ?? user.LoginName) : "user " + GlobalVars.UserID;
            string database;
            try { database = Path.GetFullPath(GlobalConst.LocalDbPath ?? ""); } catch { database = GlobalConst.LocalDbPath; }

            foreach (var dir in new[]
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, LogFolder),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ARTCare", LogFolder)
            })
            {
                foreach (var name in new[] { LogFileName,
                    Path.GetFileNameWithoutExtension(LogFileName) + "_" + started.ToString("yyyyMMdd_HHmmss") + ".xlsx" })
                {
                    try
                    {
                        Directory.CreateDirectory(dir);
                        var path = Path.Combine(dir, name);
                        using (var pack = File.Exists(path) ? new ExcelPackage(new FileInfo(path)) : new ExcelPackage())
                        {
                            var imports = LogSheet(pack, "Imports", new[] { "Imported date", "Imported by", "Source file", "Database",
                                "Patients", "Visits", "Outcomes", "ART histories" });
                            int r = (imports.Dimension == null ? 1 : imports.Dimension.End.Row) + 1;
                            imports.Cells[r, 1].Value = started;
                            imports.Cells[r, 1].Style.Numberformat.Format = "dd-mm-yyyy hh:mm:ss";
                            imports.Cells[r, 2].Value = userName;
                            imports.Cells[r, 3].Value = fileName;
                            imports.Cells[r, 4].Value = database;
                            imports.Cells[r, 5].Value = imported.Count;
                            imports.Cells[r, 6].Value = imported.Sum(p => p.Patient.Visits.Count);
                            imports.Cells[r, 7].Value = imported.Sum(p => p.Patient.Outcomes.Count);
                            imports.Cells[r, 8].Value = imported.Sum(p => p.Histories.Count);

                            var pts = LogSheet(pack, "Patients", new[] { "Imported date", "Registration No",
                                "Visits", "Outcomes", "ART histories", "Patients sheet row" });
                            r = (pts.Dimension == null ? 1 : pts.Dimension.End.Row) + 1;
                            foreach (var p in imported)
                            {
                                pts.Cells[r, 1].Value = started;
                                pts.Cells[r, 1].Style.Numberformat.Format = "dd-mm-yyyy hh:mm:ss";
                                pts.Cells[r, 2].Value = p.RegNo;
                                pts.Cells[r, 3].Value = p.Patient.Visits.Count;
                                pts.Cells[r, 4].Value = p.Patient.Outcomes.Count;
                                pts.Cells[r, 5].Value = p.Histories.Count;
                                pts.Cells[r, 6].Value = p.Row;
                                r++;
                            }
                            pack.SaveAs(new FileInfo(path));
                        }
                        LogFile = path;
                        return;
                    }
                    catch (Exception) { /* locked or read-only: try the next name / folder */ }
                }
            }
        }

        /// <summary>The log sheet with its bold header row (created the first time).</summary>
        static ExcelWorksheet LogSheet(ExcelPackage pack, string name, string[] headers)
        {
            var ws = pack.Workbook.Worksheets[name];
            if (ws != null) return ws;
            ws = pack.Workbook.Worksheets.Add(name);
            for (int c = 0; c < headers.Length; c++)
            {
                ws.Cells[1, c + 1].Value = headers[c];
                ws.Column(c + 1).Width = name == "Imports" && (c == 2 || c == 3) ? 50 : 18;
            }
            using (var h = ws.Cells[1, 1, 1, headers.Length])
            {
                h.Style.Font.Bold = true;
                h.Style.Font.Color.SetColor(Color.White);
                h.Style.Fill.PatternType = ExcelFillStyle.Solid;
                h.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(0, 0x6C, 0x66));
            }
            ws.View.FreezePanes(2, 1);
            return ws;
        }

        // =====================================================================
        // Review copy with coloured rows
        // =====================================================================
        /// <summary>
        /// Writes the review file: only rows with errors are filled red and listed.
        /// A file that is already a review copy (name ends with _ImportValidation) is
        /// updated in place; otherwise "&lt;name&gt;_ImportValidation.xlsx" is written next to it.
        /// clean = no errors left: remove all marks, the column and the sheet.
        /// </summary>
        void WriteReviewFile(ExcelPackage pack, ExcelWorksheet ps, Columns pc, ExcelWorksheet vs, Columns vc, bool clean)
        {
            MarkRows(ps, pc, patientNotes, clean);
            MarkRows(vs, vc, visitNotes, clean);

            var old = pack.Workbook.Worksheets["Import Validation"];
            if (old != null) pack.Workbook.Worksheets.Delete(old);

            var dir = Path.GetDirectoryName(fileName);
            var name = Path.GetFileNameWithoutExtension(fileName);
            result.ReviewFile = name.EndsWith(ReviewSuffix, StringComparison.OrdinalIgnoreCase)
                ? fileName
                : Path.Combine(dir, name + ReviewSuffix + ".xlsx");
            result.ReviewCleaned = clean;

            if (clean)
            {
                pack.SaveAs(new FileInfo(result.ReviewFile));
                return;
            }

            var ws = pack.Workbook.Worksheets.Add("Import Validation");
            string[] headers = { "Sheet", "Row", "Registration No", "Message" };
            for (int i = 0; i < headers.Length; i++) ws.Cells[1, i + 1].Value = headers[i];
            using (var h = ws.Cells[1, 1, 1, headers.Length])
            {
                h.Style.Font.Bold = true;
                h.Style.Font.Color.SetColor(Color.White);
                h.Style.Fill.PatternType = ExcelFillStyle.Solid;
                h.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(0, 0x6C, 0x66));
            }
            int r = 2;
            // Only errors are listed: rows without errors are not in the list.
            foreach (var m in result.Messages.Where(x => x.IsError).OrderBy(x => x.Sheet).ThenBy(x => x.Row))
            {
                ws.Cells[r, 1].Value = m.Sheet;
                ws.Cells[r, 2].Value = m.Row;
                ws.Cells[r, 3].Value = m.RegistrationNo;
                ws.Cells[r, 4].Value = m.Text;
                using (var row = ws.Cells[r, 1, r, headers.Length])
                {
                    row.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    row.Style.Fill.BackgroundColor.SetColor(ErrorColor);
                }
                r++;
            }
            ws.Column(1).Width = 12; ws.Column(2).Width = 8; ws.Column(3).Width = 18; ws.Column(4).Width = 100;
            ws.View.FreezePanes(2, 1);
            if (r > 2) ws.Cells[1, 1, r - 1, headers.Length].AutoFilter = true;

            pack.SaveAs(new FileInfo(result.ReviewFile));
        }

        const string ReviewSuffix = "_ImportValidation";
        static readonly Color ErrorColor = Color.FromArgb(255, 255, 124, 128);

        /// <summary>
        /// Every data row is first set to no fill and an empty message (clearing marks
        /// from an earlier run); then rows with errors are filled red with their reasons.
        /// clean = also remove the "Import Validation" column.
        /// </summary>
        static void MarkRows(ExcelWorksheet ws, Columns c, Dictionary<int, List<string>> notes, bool clean)
        {
            int col = c.LastColumn + 1;
            int lastRow = ws.Dimension == null ? 0 : ws.Dimension.End.Row;
            for (int r = 3; r <= lastRow; r++)
            {
                using (var row = ws.Cells[r, 1, r, col])
                    row.Style.Fill.PatternType = ExcelFillStyle.None;
                ws.Cells[r, col].Value = null;
            }

            if (clean)
            {
                // Delete the whole column: blanking the header is not enough when Excel has
                // grown the sheet's table over it (EPPlus writes the table column name back).
                if (c.HasReviewColumn) ws.DeleteColumn(col);
                return;
            }

            ws.Cells[2, col].Value = "Import Validation";
            ws.Cells[2, col].Style.Font.Bold = true;
            ws.Column(col).Width = 80;
            foreach (var kv in notes)
            {
                using (var row = ws.Cells[kv.Key, 1, kv.Key, col])
                {
                    row.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    row.Style.Fill.BackgroundColor.SetColor(ErrorColor);
                }
                ws.Cells[kv.Key, col].Value = string.Join(" | ", kv.Value);
                ws.Cells[kv.Key, col].Style.WrapText = true;
            }
        }

        // =====================================================================
        // Helpers
        // =====================================================================
        void AddPatient(PatientRow p, bool error, string text)
        {
            result.Messages.Add(new Message { Sheet = "Patients", Row = p.Row, RegistrationNo = p.RegNo, IsError = error, Text = text });
            // Only errors are marked on the row; warnings are informational.
            if (error) Note(patientNotes, p.Row, text);
            if (error) patientErrorRows.Add(p.Row);
        }

        void AddVisit(VisitRow v, bool error, string text)
        {
            result.Messages.Add(new Message { Sheet = "Visits", Row = v.Row, RegistrationNo = v.RegNo, IsError = error, Text = text });
            if (error) Note(visitNotes, v.Row, text);
            if (error) visitErrorRows.Add(v.Row);
        }

        static void Note(Dictionary<int, List<string>> notes, int row, string text)
        {
            List<string> list;
            if (!notes.TryGetValue(row, out list)) notes[row] = list = new List<string>();
            list.Add(text);
        }

        static bool IsBlank(string s)
        {
            return string.IsNullOrWhiteSpace(s) || s.Trim() == "-";
        }

        static bool IsPreArt(string s)
        {
            return Regex.IsMatch(s ?? "", @"^\s*pre\s*-?\s*art\s*$", RegexOptions.IgnoreCase);
        }

        static bool IsUnknown(string s)
        {
            return IsBlank(s) || s.Trim().Equals("unknown", StringComparison.OrdinalIgnoreCase) || s.Trim().Equals("UK", StringComparison.OrdinalIgnoreCase);
        }

        static int YesNo(string text, string field, Action<string> err)
        {
            if (IsBlank(text)) return 0;
            if (text.Equals("yes", StringComparison.OrdinalIgnoreCase)) return 1;
            if (text.Equals("no", StringComparison.OrdinalIgnoreCase)) return 2;
            err(field + " must be Yes or No (\"" + text + "\").");
            return 0;
        }

        static string D(DateTime? d)
        {
            return d.HasValue ? d.Value.ToString("dd-MM-yyyy") : "";
        }

        /// <summary>
        /// "TDF+3TC+EFV400" -> TDF, 3TC, EFV with doses. Drug names are those of
        /// RegimenProperties.xml (any letter case). A dose after the name (EFV400, EFV 400mg)
        /// must be one of that drug's doses there; otherwise the default dose for the
        /// patient's age on the regimen date is used (see AdultDose / ChildDose).
        /// </summary>
        static Regimen ParseRegimen(string text, string field, DateTime? dob, DateTime? onDate, Action<string> err)
        {
            var reg = new Regimen();
            var given = new List<string>();   // dose typed in the file, or null
            bool ok = true;
            var drugs = ARTRegimenHelper.RegimenDrugs;
            foreach (var raw in text.Split('+'))
            {
                var token = raw.Trim();
                if (token == "") continue;
                // Longest drug name the token starts with (DRV/r before DRV), then an optional dose.
                var info = drugs.Where(d => token.StartsWith(d.Id, StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(d => d.Id.Length)
                    .FirstOrDefault(d => Regex.IsMatch(token.Substring(d.Id.Length).Trim(), @"^(\(?\s*\d+(/\d+)?\s*(mg)?\s*\)?)?$", RegexOptions.IgnoreCase));
                if (info == null)
                {
                    err(field + ": \"" + token + "\" is not a known drug.");
                    ok = false;
                    continue;
                }
                string dose = null;
                var rest = Regex.Match(token.Substring(info.Id.Length), @"\d+(/\d+)?");
                if (rest.Success)
                {
                    dose = rest.Value;
                    if (info.Doses.Count > 0 && !info.Doses.Contains(dose))
                    {
                        err(field + ": " + info.Id + " " + dose + " mg is not one of its doses (" + string.Join(", ", info.Doses) + ").");
                        ok = false;
                        continue;
                    }
                }
                reg.Drugs.Add(info.Id);
                given.Add(dose);
            }
            if (ok && reg.Drugs.Count == 0)
            {
                err(field + " is empty.");
                ok = false;
            }
            if (!ok) return null;

            // Default doses: adult (age >= 15) or child (< 15) on the regimen date.
            // Children on TDF+3TC+EFV or TDF+3TC+DTG take the adult doses.
            bool child = false;
            if (dob != null)
            {
                var at = (onDate ?? DateTime.Today).Date;
                int age = at.Year - dob.Value.Year;
                if (dob.Value.Date > at.AddYears(-age)) age--;
                child = age < ChildAgeLimit;
            }
            if (child && ChildAdultDoseRegimens.Any(set => set.Length == reg.Drugs.Count
                    && set.All(d => reg.Drugs.Contains(d, StringComparer.OrdinalIgnoreCase))))
                child = false;
            var defaults = child ? ChildDose : AdultDose;
            for (int i = 0; i < reg.Drugs.Count; i++)
            {
                string dose = given[i];
                if (dose == null && !defaults.TryGetValue(reg.Drugs[i], out dose))
                {
                    // Not on the default dosage sheet: a drug with only one dose takes it.
                    var info = drugs.First(d => d.Id == reg.Drugs[i]);
                    if (info.Doses.Count == 1) dose = info.Doses[0];
                    else
                    {
                        err(field + ": no default dosage for " + reg.Drugs[i] + "; write the dose after the name (e.g. " + reg.Drugs[i] + (info.Doses.Count > 0 ? info.Doses[0] : "") + ").");
                        return null;
                    }
                }
                reg.Doses.Add(dose);
            }
            return reg;
        }

        /// <summary>
        /// Reads a date cell: a real date, an Excel serial number, or text in
        /// dd-MM-yyyy / d.M.yyyy / dd/MM/yyyy. A year only ("2019", "Year 2022"),
        /// in any date column, becomes 1 June of that year (01-06-YYYY).
        /// </summary>
        static DateTime? DateCell(Columns c, int row, string column, string label, Action<string> err)
        {
            var value = c.Value(row, column);
            if (value == null) return null;
            if (value is DateTime) return ((DateTime)value).Date;
            if (value is double)
            {
                var d = (double)value;
                if (d > 20000 && d < 80000) return DateTime.FromOADate(d).Date;
                if (d >= 1900 && d <= 2100 && d == Math.Floor(d)) return new DateTime((int)d, 6, 1);
                err(label + " is not a date (\"" + value + "\").");
                return null;
            }
            var text = Convert.ToString(value).Trim();
            if (IsBlank(text)) return null;
            double serial;
            if (Regex.IsMatch(text, @"^\d{5}(\.\d+)?$") && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out serial))
                return DateTime.FromOADate(serial).Date;
            var year = Regex.Match(text, @"^(?:year\s*)?(\d{4})$", RegexOptions.IgnoreCase);
            if (year.Success)
            {
                var y = int.Parse(year.Groups[1].Value);
                if (y >= 1900 && y <= 2100) return new DateTime(y, 6, 1);
                err(label + " has an invalid year (\"" + text + "\").");
                return null;
            }
            DateTime parsed;
            if (DateTime.TryParseExact(text, new[] { "dd-MM-yyyy", "d-M-yyyy", "dd/MM/yyyy", "d/M/yyyy", "d.M.yyyy", "dd.MM.yyyy", "yyyy-MM-dd", "d-MMM-yyyy", "dd-MMM-yyyy", "d-MMM-yy", "dd-MMM-yy" },
                CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
                return parsed.Date;
            err(label + " is not a date (\"" + text + "\").");
            return null;
        }

        /// <summary>Finds columns by header text in row 2, ignoring case, spaces, punctuation and "(DD-MM-YYYY)".</summary>
        class Columns
        {
            readonly ExcelWorksheet ws;
            readonly Dictionary<string, int> map = new Dictionary<string, int>();
            /// <summary>Last filled header in row 2 of the whole sheet; the review column goes after it.</summary>
            public int LastColumn;
            /// <summary>Number of columns the import uses (A..AR for patients, A..K for visits).</summary>
            public readonly int UsedColumns;
            /// <summary>How many of the used columns have a header in row 2.</summary>
            public int UsedFilled;

            /// <summary>
            /// Only the first usedColumns columns are looked up by header; later columns
            /// (formulas, feedback, notes) are not part of the import.
            /// </summary>
            public Columns(ExcelWorksheet ws, int usedColumns)
            {
                this.ws = ws;
                UsedColumns = usedColumns;
                if (ws.Dimension == null) return;
                for (int c = 1; c <= ws.Dimension.End.Column; c++)
                {
                    var key = Key(Convert.ToString(ws.Cells[2, c].Value));
                    if (key == "") continue;
                    LastColumn = c;
                    if (c > usedColumns) continue;
                    UsedFilled++;
                    if (!map.ContainsKey(key)) map[key] = c;
                }
                // Keep the review column out of LastColumn when re-validating a review copy.
                if (LastColumn > usedColumns && Key(Convert.ToString(ws.Cells[2, LastColumn].Value)) == Key("Import Validation"))
                {
                    LastColumn--;   // so LastColumn + 1 is the existing review column
                    HasReviewColumn = true;
                }
            }

            /// <summary>Header text in row 2 of a column.</summary>
            public string Header(int column) { return Convert.ToString(ws.Cells[2, column].Value)?.Trim() ?? ""; }

            /// <summary>True when the header of the given column matches the name.</summary>
            public bool HeaderIs(int column, string name) { return Key(Header(column)) == Key(name); }

            /// <summary>The sheet has a trailing "Import Validation" column from an earlier run.</summary>
            public bool HasReviewColumn;

            static string Key(string header)
            {
                var s = Regex.Replace(header ?? "", @"\(\s*dd-mm-yyyy\s*\)", "", RegexOptions.IgnoreCase).ToLowerInvariant();
                return Regex.Replace(s, "[^a-z0-9]", "");
            }

            int Find(string name)
            {
                var key = Key(name);
                int col;
                if (map.TryGetValue(key, out col)) return col;
                // Prefix match for long headers such as "Age (Year) if D.O.B is not applicable".
                var hit = map.Where(kv => kv.Key.StartsWith(key)).OrderBy(kv => kv.Key.Length).FirstOrDefault();
                if (hit.Key != null) return hit.Value;
                if (key == "name" && map.TryGetValue("patientname", out col)) return col;
                return 0;
            }

            public bool Has(string name) { return Find(name) > 0; }

            public IEnumerable<string> Missing(IEnumerable<string> names) { return names.Where(n => !Has(n)); }

            public object Value(int row, string name)
            {
                var col = Find(name);
                if (col == 0) return null;
                var v = ws.Cells[row, col].Value;
                if (v is string && string.IsNullOrWhiteSpace((string)v)) return null;
                return v;
            }

            public string Text(int row, string name)
            {
                var v = Value(row, name);
                if (v == null) return "";
                if (v is double) return ((double)v).ToString(CultureInfo.InvariantCulture);
                return Convert.ToString(v, CultureInfo.InvariantCulture).Trim();
            }
        }
    }
}
