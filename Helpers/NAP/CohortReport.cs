using OfficeOpenXml;
using OpenMRSLite.DAL;
using OpenMRSLite.Models.Local;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace OpenMRSLite.Helpers.NAP
{
    public class CohortReport
    {
        private string OutputFileName;
        private int Year;
        private int OneYear;
        private int TwoYear;
        private int FiveYear;
        private string SiteName;

        public const int Type_New = 1;
        public const int Type_Tin = 2;
        public const int Type_Tout = 3;
        public const int Type_OnTx = 4;
        public const int Type_Vl = 41;
        public const int Type_Vl_1000 = 42;
        public const int Type_Expired = 5;
        public const int Type_Lfu = 6;
        public const int Type_Stop = 7;
        public const int Type_Unknown = 8;

        public const string DATE_FORMAT = "dd-MMM-yyyy";

        public CohortReportDataModel OneYearCohort { get; set; } = new CohortReportDataModel();
        public CohortReportDataModel TwoYearCohort { get; set; } = new CohortReportDataModel();
        public CohortReportDataModel FiveYearCohort { get; set; } = new CohortReportDataModel();

        const int MALE = 1;
        const int FEMALE = 2;

        private Dictionary<int, string> MonthArr = new Dictionary<int, string> {
            {1,"January"},{2,"February"},{3,"March"},{4,"April"},{5,"May"},{6,"June"},
            {7,"July" },{8,"August"},{9,"September"},{10,"October"},{11,"November"},{12,"December"}
        };

        public CohortReport(string fileName, int year, string siteName = "")
        {
            this.OutputFileName = fileName;
            this.Year = year;
            this.OneYear = year - 1;
            this.TwoYear = year - 2;
            this.FiveYear = year - 5;
            this.SiteName = siteName;
        }

        public void generateReport()
        {
            try
            {
                GetAllPatientList();
                SaveToExcel();
                MessageBox.Show("Yearly Cohort Report is successfully exported.", "OpenMRS Reports");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Monthly Report Error");
            }
        }

        private void GetAllPatientList()
        {
            var db = LocalDb.Instance.db;
            try
            {
                var ptList = db.Table<PatientModel>().ToList().Where(x => x.ArtStartDt.HasValue && x.ArtStartDt.Value.Year < this.Year).ToList();
                var PatientWithVisit = db.Table<VisitModel>().ToList().Where(x => x.VisitDt != null && x.VisitDt.Year <= this.Year)
                                        .Select(x => x.PatientId).Distinct().ToList();
                // all valid patients who were started art before reporting year
                var validPatients = ptList.Where(x => PatientWithVisit.Contains(x.PatientId.Value)).ToList();
                
                //var validPatientsId = validPatients.Select(x => x.PatientId).ToList();
                //if (GlobalConst.MultipleSite && !string.IsNullOrEmpty(siteName))
                //allPatients = allPatients.Where(x => x.SiteName == siteName).ToList();
                
                // get all outcome before reporting year
                var outcomeList = db.Table<OutcomeModel>().ToList().Where(x =>  x.OutcomeReportDt.HasValue && x.OutcomeReportDt != null && x.OutcomeReportDt.Value.Year <= this.Year).ToList();
                // get all visit before reporting year
                var validVisits = db.Table<VisitModel>().ToList().Where(x => x.VisitDt != null && x.VisitDt.Year <= this.Year).Select(x => x).ToList();

                GetPatienttListByMonthYear(validPatients, validVisits, outcomeList, OneYearCohort, this.OneYear, "12 Months");
                GetPatienttListByMonthYear(validPatients, validVisits, outcomeList, TwoYearCohort, this.TwoYear, "24 Months");
                GetPatienttListByMonthYear(validPatients, validVisits, outcomeList, FiveYearCohort, this.FiveYear, "60 Months");
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Get Patient List In Catch: " + ex.Message);
            }
        }
        private void GetPatienttListByMonthYear(
            List<PatientModel> allPatients,
            List<VisitModel> allVisit,
            List<OutcomeModel> allOutcome,
            CohortReportDataModel cohort,
            int Yr,
            string Yearly)
        {
            foreach (var mth in MonthArr)
            {
                var patientList = GetPatientList(allPatients, allVisit, allOutcome, mth.Key, Yr);
                cohort.ReportingYear = Yearly;
                var lastDayOfMonth = DateTime.DaysInMonth(this.Year, mth.Key);
                DateTime lastDate = new DateTime(this.Year, mth.Key, lastDayOfMonth);
                //DateTime lastDate = DateTime.Parse(String.Concat(lastDayOfMonth, "/", mth.Key, "/", this.Year));
                cohort.GetReportData(patientList, lastDate, mth.Value);
            }
        }

        private List<PatientInfoModel> GetPatientList(
            List<PatientModel> allPatients,
            List<VisitModel> allVisits,
            List<OutcomeModel> alloutcome,
            int artMth, int artYr)
        {
            // last reporting day in each month
            var lastDayOfMonth = DateTime.DaysInMonth(this.Year, artMth);
            DateTime lastDate = new DateTime(this.Year, artMth, lastDayOfMonth);
            //DateTime lastDate = DateTime.Parse(String.Concat(lastDayOfMonth, "/", artMth, "/", this.Year));
            var validPatients = allPatients.Where(x => x.ArtStartDt.HasValue
                                && x.ArtStartDt.Value.Month == artMth && x.ArtStartDt.Value.Year == artYr).ToList();
            var validPatientsId = validPatients.Select(x => x.PatientId).ToList();
            //if (GlobalConst.MultipleSite && !string.IsNullOrEmpty(siteName))
            //allPatients = allPatients.Where(x => x.SiteName == siteName).ToList();
            
            if (validPatients.Count > 0)
            {
                //outcome.OutcomeReportDt.HasValue? outcome.OutcomeReportDt: outcome.OutcomeDt;
                // get last outcome
                var outcomeList = alloutcome.Where(x => validPatientsId.Contains(x.PatientId)
                                    && x.OutcomeReportDt.HasValue && x.OutcomeReportDt != null
                                    && x.OutcomeReportDt.Value.Date <= lastDate.Date)
                                    .OrderByDescending(x => x.OutcomeReportDt).ToList().GroupBy(
                                        x => x.PatientId,
                                        (key, g) => new { patientId = key, outcome = g.FirstOrDefault() }
                                    ).Select(x => x.outcome).ToList();
                // get first visit 
                var enrollVisits = allVisits.Where(x => validPatientsId.Contains(x.PatientId)
                                    && x.VisitDt != null && x.VisitDt.Date <= lastDate.Date)
                                    .OrderBy(x => x.VisitDt).ToList().GroupBy(
                                        x => x.PatientId,
                                        (key, g) => new { patientId = key, enroll = g.FirstOrDefault() }
                                    ).Select(x => x.enroll).ToList();

                //last vl result
                var viralLoad = allVisits.Where(x => validPatientsId.Contains(x.PatientId)
                                    && x.VisitDt != null && x.VisitDt.Date <= lastDate.Date
                                    && x.VL.HasValue && x.VL != null)
                                    .Select(x => x).OrderByDescending(x => x.VisitDt).GroupBy(
                                        x => x.PatientId,
                                        (key, g) => new { patientId = key, vl = g.FirstOrDefault() }
                                    ).Select(x => x.vl).ToList();

                var validVisits = allVisits.Where(x => validPatientsId.Contains(x.PatientId)
                                    && x.VisitDt != null && x.VisitDt.Date <= lastDate.Date)
                                    .OrderByDescending(x => x.VisitDt).ToList().GroupBy(
                                        x => x.PatientId,
                                        (key, g) => new { PatientId = key, visit = g.FirstOrDefault() }
                                    ).Select(x => x.visit).ToList();

                var query = from pt in validPatients
                            join visit in validVisits on pt.PatientId equals visit.PatientId into visitList
                            from vt in visitList.DefaultIfEmpty()
                            join outcome in outcomeList on pt.PatientId equals outcome.PatientId into outList
                            from oute in outList.DefaultIfEmpty()
                            join vl in viralLoad on pt.PatientId equals vl.PatientId into vlList
                            from viral in vlList.DefaultIfEmpty()
                            join en in enrollVisits on pt.PatientId equals en.PatientId into enList
                            from enroll in enList.DefaultIfEmpty()
                            where enroll != null && enroll.VisitDt <= lastDate
                            select new { pt, vt, oute, viral, enroll };

                var patientList = query.Select(x =>
                {
                    PatientInfoModel data = new PatientInfoModel();
                    data.PatientId = x.pt.PatientId.Value;
                    data.Name = x.pt.Name;
                    data.SiteName = x.pt.SiteName;
                    data.ArtId = x.pt.ArtId;
                    data.IngoId = x.pt.IngoId;
                    data.Gender = x.pt.Gender;
                    data.DOB = x.pt.DOB;
                    data.ArtStartDt = x.pt.ArtStartDt;
                    data.ArtBefore = x.pt.ArtBefore;
                    data.ArtHistoryType = x.pt.ArtHistoryType;                    
                    if (x.vt != null)
                    {
                        data.LastVisitDt = x.vt.VisitDt;
                        data.NextVisitDt = x.vt.NextVisitDt;
                        data.CurrentRegimen = x.vt.ArtDrugCombined;
                        data.ArtChangeType = x.vt.ArtChangeType;
                    }
                    if (x.oute != null)
                    {
                        data.OutcomeDt = x.oute.OutcomeDt;
                        data.OutcomeReportDt = x.oute.OutcomeReportDt;
                        data.OutcomeType = x.oute.OutcomeType;
                    }
                    if (x.viral != null)
                    {
                        data.VL = x.viral.VL;
                        if (x.viral.VLResultDt.HasValue)
                            data.VLResultDt = x.viral.VLResultDt;
                        else if (x.viral.VLSampleCollectDt.HasValue)
                            data.VLResultDt = x.viral.VLSampleCollectDt;
                        else
                            data.VLResultDt = x.viral.VisitDt;
                    }
                    if (x.enroll != null) data.EnrollDt = x.enroll.VisitDt;

                    if (data.ArtBefore && data.ArtHistoryType == GlobalVars.EARLIER_LIFE_LONG_ART)
                        data.TransferInDt = x.pt.TransferInDt.HasValue? x.pt.TransferInDt.Value : data.EnrollDt;
                    return data;
                }).ToList();
                return patientList;
            }
            return new List<PatientInfoModel>();
        }

        private bool SaveToExcel()
        {
            string templatePath = "./CohortYearly.xlsx";
            FileInfo fi = new FileInfo(templatePath);
            if (!File.Exists(templatePath))
                return false;

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using (var p = new ExcelPackage(fi))
            {
                var wb = p.Workbook;
                AddAllYearsDetails(wb, "Detail");

                ExcelWorksheet rp = wb.Worksheets["ART Cohort"];

                #region One Year Cohort
                WriteCohortTotal(wb, "1", rp, OneYearCohort.NewArt, OneYearCohort.TransferIn, OneYearCohort.TransferOut, 4);

                WriteCohort(wb, "1.1", rp, OneYearCohort.NewArt, 5);
                WriteCohort(wb, "1.2", rp, OneYearCohort.TransferIn, 6);
                WriteCohort(wb, "1.3", rp, OneYearCohort.TransferOut, 7);
                WriteCohort(wb, "1.4", rp, OneYearCohort.StillOnTx, 8);
                WriteCohort(wb, "1.4.1", rp, OneYearCohort.VlTest, 9);
                WriteCohort(wb, "1.4.2", rp, OneYearCohort.VlResult, 10);
                WriteCohort(wb, "1.5", rp, OneYearCohort.Expired, 11);
                WriteCohort(wb, "1.6", rp, OneYearCohort.Lfu, 12);
                WriteCohort(wb, "1.7", rp, OneYearCohort.StopArt, 13);

                var unknownList1 = GetYearlyList(OneYearCohort.Unknown);
                AddDetailSheet(wb, "12M Unknown", unknownList1);
                #endregion

                #region Two Year Cohort
                WriteCohortTotal(wb, "2", rp, TwoYearCohort.NewArt, TwoYearCohort.TransferIn, TwoYearCohort.TransferOut, 16);

                WriteCohort(wb, "2.1", rp, TwoYearCohort.NewArt, 17);
                WriteCohort(wb, "2.2", rp, TwoYearCohort.TransferIn, 18);
                WriteCohort(wb, "2.3", rp, TwoYearCohort.TransferOut, 19);
                WriteCohort(wb, "2.4", rp, TwoYearCohort.StillOnTx, 20);
                WriteCohort(wb, "2.5", rp, TwoYearCohort.Expired, 21);
                WriteCohort(wb, "2.6", rp, TwoYearCohort.Lfu, 22);
                WriteCohort(wb, "2.7", rp, TwoYearCohort.StopArt, 23);
                
                var unknownList2 = GetYearlyList(TwoYearCohort.Unknown);
                AddDetailSheet(wb, "24M Unknown", unknownList2);
                #endregion

                #region Five Year Cohort
                WriteCohortTotal(wb, "3", rp, FiveYearCohort.NewArt, FiveYearCohort.TransferIn, FiveYearCohort.TransferOut, 26);

                WriteCohort(wb, "3.1", rp, FiveYearCohort.NewArt, 27);
                WriteCohort(wb, "3.2", rp, FiveYearCohort.TransferIn, 28);
                WriteCohort(wb, "3.3", rp, FiveYearCohort.TransferOut, 29);
                WriteCohort(wb, "3.4", rp, FiveYearCohort.StillOnTx, 30);
                WriteCohort(wb, "3.5", rp, FiveYearCohort.Expired, 31);
                WriteCohort(wb, "3.6", rp, FiveYearCohort.Lfu, 32);
                WriteCohort(wb, "3.7", rp, FiveYearCohort.StopArt, 33);

                var unknownList5 = GetYearlyList(FiveYearCohort.Unknown);
                AddDetailSheet(wb, "60M Unknown", unknownList5);
                #endregion

                FileInfo outFile = new FileInfo(OutputFileName);
                p.SaveAs(outFile);
            }
            return true;
        }

        private ExcelWorkbook AddAllYearsDetails(ExcelWorkbook wb, string name)
        {
            List<PatientInfoModel> allPatients = new List<PatientInfoModel>();
            allPatients.AddRange(OneYearCohort.AllPatients);
            allPatients.AddRange(TwoYearCohort.AllPatients);
            allPatients.AddRange(FiveYearCohort.AllPatients);
            ExcelWorksheet ws = wb.Worksheets[name];

            int counter = 2;
            foreach (var pt in allPatients)
            {
                ws.Cells[counter, 1].Value = counter - 1;
                ws.Cells[counter, 2].Value = pt.Reporting_Month;
                ws.Cells[counter, 3].Value = pt.Reporting_Year;
                ws.Cells[counter, 4].Value = pt.Name;
                ws.Cells[counter, 5].Value = pt.ArtId;
                ws.Cells[counter, 6].Value = pt.IngoId;
                ws.Cells[counter, 7].Value = pt.Gender == MALE ? "Male" : "Female";
                ws.Cells[counter, 8].Value = pt.Age;
                ws.Cells[counter, 9].Value = pt.Enrollment;

                if (pt.ArtStartDt.HasValue && pt.ArtStartDt != null)
                    ws.Cells[counter, 10].Value = pt.ArtStartDt.Value.ToString(DATE_FORMAT);
                else ws.Cells[counter, 10].Value = pt.ArtStartDt;

                ws.Cells[counter, 11].Value = pt.CurrentRegimen;
                ws.Cells[counter, 12].Value = pt.Latest_Status;
                if (pt.OutcomeReportDt.HasValue && pt.OutcomeReportDt != null)
                    ws.Cells[counter, 13].Value = pt.OutcomeReportDt.Value.ToString(DATE_FORMAT);
                else ws.Cells[counter, 13].Value = pt.OutcomeReportDt;

                if (pt.LastVisitDt.HasValue && pt.LastVisitDt != null)
                    ws.Cells[counter, 14].Value = pt.LastVisitDt.Value.ToString(DATE_FORMAT);
                else ws.Cells[counter, 14].Value = pt.LastVisitDt;

                if (pt.NextVisitDt.HasValue && pt.NextVisitDt != null)
                    ws.Cells[counter, 15].Value = pt.NextVisitDt.Value.ToString(DATE_FORMAT);
                else ws.Cells[counter, 15].Value = pt.NextVisitDt;

                ws.Cells[counter, 16].Value = pt.VL;

                if (pt.VLResultDt.HasValue && pt.VLResultDt != null)
                    ws.Cells[counter, 17].Value = pt.VLResultDt.Value.ToString(DATE_FORMAT);
                else ws.Cells[counter, 17].Value = pt.VLResultDt;                
                
                counter++;
            }
            return wb;
        }

        private ExcelWorksheet WriteCohortTotal(ExcelWorkbook wb, string name, ExcelWorksheet ws,
            YearlyCohortDataModel cohortNew, YearlyCohortDataModel cohortTin, YearlyCohortDataModel cohortTout, int count)
        {
            List<PatientInfoModel> allPatients_Male_C = new List<PatientInfoModel>();
            List<PatientInfoModel> allPatients_Male_A = new List<PatientInfoModel>();
            List<PatientInfoModel> allPatients_Female_C = new List<PatientInfoModel>();
            List<PatientInfoModel> allPatients_Female_A = new List<PatientInfoModel>();

            List<PatientInfoModel> outPatients_Male_C = new List<PatientInfoModel>();
            List<PatientInfoModel> outPatients_Male_A = new List<PatientInfoModel>();
            List<PatientInfoModel> outPatients_Female_C = new List<PatientInfoModel>();
            List<PatientInfoModel> outPatients_Female_A = new List<PatientInfoModel>();

            List<PatientInfoModel> AllPatients = new List<PatientInfoModel>();
            foreach (var mth in MonthArr)
            {
                allPatients_Male_C.AddRange(cohortNew.YearlyCount[mth.Value].ChildMaleList);
                allPatients_Male_A.AddRange(cohortNew.YearlyCount[mth.Value].AdultMaleList);
                allPatients_Female_C.AddRange(cohortNew.YearlyCount[mth.Value].ChildFemaleList);
                allPatients_Female_A.AddRange(cohortNew.YearlyCount[mth.Value].AdultFemaleList);

                allPatients_Male_C.AddRange(cohortTin.YearlyCount[mth.Value].ChildMaleList);
                allPatients_Male_A.AddRange(cohortTin.YearlyCount[mth.Value].AdultMaleList);
                allPatients_Female_C.AddRange(cohortTin.YearlyCount[mth.Value].ChildFemaleList);
                allPatients_Female_A.AddRange(cohortTin.YearlyCount[mth.Value].AdultFemaleList);

                outPatients_Male_C.AddRange(cohortTout.YearlyCount[mth.Value].ChildMaleList);
                outPatients_Male_A.AddRange(cohortTout.YearlyCount[mth.Value].AdultMaleList);
                outPatients_Female_C.AddRange(cohortTout.YearlyCount[mth.Value].ChildFemaleList);
                outPatients_Female_A.AddRange(cohortTout.YearlyCount[mth.Value].AdultFemaleList);
            }
            var finalList_Male_C = allPatients_Male_C.Except(outPatients_Male_C).ToList();
            var finalList_Male_A = allPatients_Male_A.Except(outPatients_Male_A).ToList();
            var finalList_Female_C = allPatients_Female_C.Except(outPatients_Female_C).ToList();
            var finalList_Female_A = allPatients_Female_A.Except(outPatients_Female_A).ToList();

            AllPatients.AddRange(finalList_Male_C);
            AllPatients.AddRange(finalList_Male_A);
            AllPatients.AddRange(finalList_Female_C);
            AllPatients.AddRange(finalList_Female_A);

            ws.Cells[count, 2].Value = finalList_Male_C.Count;
            ws.Cells[count, 3].Value = finalList_Male_A.Count;
            ws.Cells[count, 4].Value = finalList_Female_C.Count;
            ws.Cells[count, 5].Value = finalList_Female_A.Count;
            ws.Cells[count, 6].Value = finalList_Male_C.Count + finalList_Male_A.Count + finalList_Female_C.Count + finalList_Female_A.Count;

            AddDetailSheet(wb, name, AllPatients);
            return ws;
        }

        private ExcelWorksheet WriteCohort(ExcelWorkbook wb, string name, ExcelWorksheet ws, YearlyCohortDataModel cohort, int count)
        {
            ws.Cells[count, 2].Value = cohort.ChildMaleTotal;
            ws.Cells[count, 3].Value = cohort.AdultMaleTotal;
            ws.Cells[count, 4].Value = cohort.ChildFemaleTotal;
            ws.Cells[count, 5].Value = cohort.AdultFemaleTotal;
            ws.Cells[count, 6].Value = cohort.YearlyTotal;

            var allPatients = GetYearlyList(cohort);
            AddDetailSheet(wb, name, allPatients);
            return ws;
        }
        
        private List<PatientInfoModel> GetYearlyList(YearlyCohortDataModel cohort)
        {
            List<PatientInfoModel> allPatients = new List<PatientInfoModel>();
            foreach (var mth in MonthArr)
            {
                allPatients.AddRange(cohort.YearlyCount[mth.Value].ChildMaleList);
                allPatients.AddRange(cohort.YearlyCount[mth.Value].AdultMaleList);
                allPatients.AddRange(cohort.YearlyCount[mth.Value].ChildFemaleList);
                allPatients.AddRange(cohort.YearlyCount[mth.Value].AdultFemaleList);
            }
            return allPatients;
        }

        private ExcelWorkbook AddDetailSheet(ExcelWorkbook wb, string name, List<PatientInfoModel> allPatients)
        {
            ExcelWorksheet ws = wb.Worksheets.Add(name);
            ws.Cells[1, 1].Value = "No";
            ws.Cells[1, 2].Value = "ART ID";
            ws.Cells[1, 3].Value = "INGO ID";
            ws.Cells[1, 4].Value = "Site Name";
            ws.Cells[1, 5].Value = "Name";
            ws.Cells[1, 6].Value = "Age";
            ws.Cells[1, 7].Value = "Gender";
            ws.Cells[1, 8].Value = "Enroll Date";
            ws.Cells[1, 9].Value = "Art Start Date";
            ws.Cells[1, 10].Value = "Current Regimen";
            ws.Cells[1, 11].Value = "Last Visit Date";
            ws.Cells[1, 12].Value = "Next Visit Date";
            ws.Cells[1, 13].Value = "Vl";
            ws.Cells[1, 14].Value = "Vl Result Date";

            int counter = 2;
            foreach (var pt in allPatients)
            {
                ws.Cells[counter, 1].Value = counter - 1;
                ws.Cells[counter, 2].Value = pt.ArtId;
                ws.Cells[counter, 3].Value = pt.IngoId;
                ws.Cells[counter, 4].Value = pt.SiteName;
                ws.Cells[counter, 5].Value = pt.Name;
                ws.Cells[counter, 6].Value = pt.Age;
                ws.Cells[counter, 7].Value = pt.Gender == MALE ? "Male" : "Female";

                if (pt.EnrollDt.HasValue && pt.EnrollDt != null)
                    ws.Cells[counter, 8].Value = pt.EnrollDt.Value.ToString(DATE_FORMAT);
                else ws.Cells[counter, 8].Value = pt.EnrollDt;

                if (pt.ArtStartDt.HasValue && pt.ArtStartDt != null)
                    ws.Cells[counter, 9].Value = pt.ArtStartDt.Value.ToString(DATE_FORMAT);
                else ws.Cells[counter, 9].Value = pt.ArtStartDt;

                ws.Cells[counter, 10].Value = pt.CurrentRegimen;

                if (pt.LastVisitDt.HasValue && pt.LastVisitDt != null)
                    ws.Cells[counter, 11].Value = pt.LastVisitDt.Value.ToString(DATE_FORMAT);
                else ws.Cells[counter, 11].Value = pt.LastVisitDt;

                if (pt.NextVisitDt.HasValue && pt.NextVisitDt != null)
                    ws.Cells[counter, 12].Value = pt.NextVisitDt.Value.ToString(DATE_FORMAT);
                else ws.Cells[counter, 12].Value = pt.NextVisitDt;

                ws.Cells[counter, 13].Value = pt.VL;
                if (pt.VLResultDt.HasValue && pt.VLResultDt != null)
                    ws.Cells[counter, 14].Value = pt.VLResultDt.Value.ToString(DATE_FORMAT);
                else ws.Cells[counter, 14].Value = pt.VLResultDt;
                counter++;
            }
            return wb;
        }
    }
}
