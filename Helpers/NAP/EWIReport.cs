using OfficeOpenXml;
using OpenMRSLite.DAL;
using OpenMRSLite.Helpers;
using OpenMRSLite.Models.Local;
using Org.BouncyCastle.Asn1.Tsp;
using Syncfusion.UI.Xaml.Charts;
using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace OpenMRSLite.Helpers.NAP
{
    public class EWIReport
    {
        private string outputFileName;
        private DateTime startDt;
        private DateTime endDt;
        private string siteName;
        public const string DATE_FORMAT = "dd-MMM-yyyy";

        const int Male = 1;
        const int Female = 2;

        public EWIReport(string fileName, DateTime startDt, DateTime endDt, string siteName = "")
        {
            this.outputFileName = fileName;
            this.startDt = startDt;
            this.endDt = endDt;
            this.siteName = siteName;
        }
        public void generateReport()
        {
            try
            {
                var table = getPatients();
                var tableData = getReportTableData(table);
                saveTable(tableData);
                MessageBox.Show("EWI Report is successfully exported.", "OpenMRS Reports");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "EWI Report");
            }
        }

        
        private List<PatientInfoModel> getPatients()
        {
            List<PatientInfoModel> ptData = new List<PatientInfoModel>();
            var db = LocalDb.Instance.db;
            var allPatients = db.Table<PatientModel>().ToList();

            if (GlobalConst.MultipleSite && !string.IsNullOrEmpty(siteName))
                allPatients = allPatients.Where(x => x.SiteName == siteName).ToList();
            var allPatientIds = allPatients.Select(x => x.PatientId).Distinct().ToList();

            var allVisits = db.Table<VisitModel>().ToList();
            var allOutcomes = db.Table<OutcomeModel>().ToList();
            var allArtHistories = db.Table<ArtHistoryModel>().ToList();

            var validVisits = allVisits.Where(x => x.VisitDt <= endDt).ToList();
            var validOutcomes = allOutcomes.Where(x => x.OutcomeReportDt <= endDt).ToList();

            var latestVisitByPatient = new Dictionary<int, VisitModel>();
            var earliestVisitByPatient = new Dictionary<int, VisitModel>();
            var firstVisitOfReportingYear = new Dictionary<int, VisitModel>();
            var secondVisitOfReportingYear = new Dictionary<int, VisitModel>();

            foreach (var v in validVisits)
            {
                var id = v.PatientId;
                if (!latestVisitByPatient.TryGetValue(id, out var lv) || v.VisitDt > lv.VisitDt)
                    latestVisitByPatient[id] = v;
                if (!earliestVisitByPatient.TryGetValue(id, out var ev) || v.VisitDt < ev.VisitDt)
                    earliestVisitByPatient[id] = v;

                // Only consider visits inside the reporting period for first/second
                var vd = v.VisitDt.Date;
                if (vd < startDt.Date || vd > endDt.Date) continue;

                // first / second earliest in reporting period
                if (!firstVisitOfReportingYear.TryGetValue(id, out var first))
                {
                    firstVisitOfReportingYear[id] = v;
                    continue;
                }

                if (v.VisitDt < first.VisitDt)
                {
                    // shift existing first to second
                    secondVisitOfReportingYear[id] = first;
                    firstVisitOfReportingYear[id] = v;
                }
                else if (v.VisitDt > first.VisitDt)
                {
                    // candidate for second (keep the earliest candidate after first)
                    if (!secondVisitOfReportingYear.TryGetValue(id, out var second) || v.VisitDt < second.VisitDt)
                        secondVisitOfReportingYear[id] = v;
                }
            }

            var latestOutcomeByPatient = new Dictionary<int, OutcomeModel>();
            foreach (var o in validOutcomes)
            {
                var id = o.PatientId;
                if (!latestOutcomeByPatient.TryGetValue(id, out var lo) || o.OutcomeReportDt > lo.OutcomeReportDt)
                    latestOutcomeByPatient[id] = o;
            }

            // link to dictionaries
            foreach (var pt in allPatients)
            {
                var id = pt.PatientId.Value;
                earliestVisitByPatient.TryGetValue(id, out var enroll);
                latestVisitByPatient.TryGetValue(id, out var visit);
                latestOutcomeByPatient.TryGetValue(id, out var outcome);

                firstVisitOfReportingYear.TryGetValue(id, out var first);
                secondVisitOfReportingYear.TryGetValue(id, out var second);

                // If there is no visit, skip the patient
                if (enroll == null) continue;

                var PtInfo = new PatientInfoModel
                {
                    ReportingLastDay = endDt,
                    EnrollDt = enroll.VisitDt,

                    PatientId = id,
                    SiteName = pt.SiteName,
                    Name = pt.Name,
                    ArtId = pt.ArtId,
                    IngoId = pt.IngoId,
                    IngoName = pt.IngoName,
                    Gender = pt.Gender,
                    DOB = pt.DOB,

                    ArtLine = visit.ArtLine,
                    CurrentRegimen = visit.ArtDrugCombined,
                    Dosage = visit.ArtDosageCombined,

                    PrevArtLine = first != null? first.ArtLine : 0,
                    PrevCurrentRegimen = first != null ? first.ArtDrugCombined : null,

                    LastVisitDt = visit.VisitDt,
                    NextVisitDt = visit.NextVisitDt,
                };

                #region for first ART order date
                DateTime? histroryARTDt = null;
                var artHistory = allArtHistories.Where(x => x.PatientId == id).OrderBy(x => x.ArtStartDt).FirstOrDefault();
                if (artHistory != null) histroryARTDt = artHistory.ArtStartDt;

                if (enroll != null)
                {
                    var OnARTVt = validVisits.Where(x => x.PatientId == id && x.ArtDrugCount != 0
                                    && x.VisitDt.Date >= enroll.VisitDt.Date && x.VisitDt.Date <= endDt).OrderBy(x => x.VisitDt).FirstOrDefault();
                    if (OnARTVt != null)
                    {
                        if (pt.ArtBefore && pt.ArtHistoryType == GlobalVars.EARLIER_LIFE_LONG_ART)
                        {
                            PtInfo.ArtStartDt = histroryARTDt ?? OnARTVt.VisitDt;
                            PtInfo.TransferInDt = OnARTVt.VisitDt;
                        }
                        else PtInfo.ArtStartDt = OnARTVt.VisitDt;
                    }
                    else continue; // If ART is not started by the end of reporting period, skip the patient
                }
                #endregion

                #region Calculate current status and status update date
                PtInfo.Latest_Status = "Ongoing";
                PtInfo.OutcomeReportDt = outcome != null ? outcome.OutcomeReportDt?? outcome.OutcomeDt : (DateTime?)null;

                if (PtInfo.OutcomeReportDt != null) 
                {
                    if(PtInfo.OutcomeReportDt.Value.Date < visit.VisitDt.Date) 
                    {
                        if (visit.NextVisitDt >= endDt)
                        {
                            PtInfo.Latest_Status = "Ongoing";
                            PtInfo.OutcomeReportDt = (DateTime?)null;
                        }
                        else if (visit.NextVisitDt.AddDays(GlobalVars.LFU_COUNT) > endDt)
                        {
                            PtInfo.Latest_Status = "Missing";
                            PtInfo.OutcomeReportDt = visit.NextVisitDt.AddDays(GlobalVars.LFU_COUNT);
                        }
                        else if (visit.NextVisitDt.AddDays(GlobalVars.LFU_COUNT) <= endDt)
                        {
                            PtInfo.Latest_Status = "LFU";
                            PtInfo.OutcomeReportDt = visit.NextVisitDt.AddDays(GlobalVars.LFU_COUNT);
                        }
                    }
                    else
                    {
                        PtInfo.OutcomeReportDt = outcome.OutcomeReportDt;
                        if (outcome.OutcomeType == GlobalVars.EOF_Death)
                        {
                            PtInfo.Latest_Status = "Death";
                        }
                        else if(outcome.OutcomeType == GlobalVars.EOF_LFU)
                        {
                            PtInfo.Latest_Status = "LFU";
                        }
                        else if (outcome.OutcomeType == GlobalVars.EOF_TransferOut)
                        {
                            PtInfo.Latest_Status = "Transferred out";
                        }
                    }
                }
                else
                {
                    if (visit.NextVisitDt >= endDt)
                    {
                        PtInfo.Latest_Status = "Ongoing";
                        PtInfo.OutcomeReportDt = (DateTime?)null;
                    }
                    else if (visit.NextVisitDt.AddDays(GlobalVars.LFU_COUNT) > endDt)
                    {
                        PtInfo.Latest_Status = "Missing";
                        PtInfo.OutcomeReportDt = visit.NextVisitDt.AddDays(GlobalVars.LFU_COUNT);
                    }
                    else if (visit.NextVisitDt.AddDays(GlobalVars.LFU_COUNT) <= endDt)
                    {
                        PtInfo.Latest_Status = "LFU";
                        PtInfo.OutcomeReportDt = visit.NextVisitDt.AddDays(GlobalVars.LFU_COUNT);
                    }
                }
                
                if (visit.ArtChangeType == GlobalVars.ART_STOP)
                {
                    if ((PtInfo.OutcomeReportDt == null) 
                        || (PtInfo.OutcomeReportDt != null && PtInfo.OutcomeReportDt.Value.Date < visit.VisitDt.Date))
                    {
                        PtInfo.Latest_Status = "Stop";
                        PtInfo.OutcomeReportDt = visit.VisitDt;
                    }
                }
                #endregion

                #region Determine first outcome between first and second visit of reporting period
                if (first != null && second != null)
                {
                    PtInfo.FirstVisitByRptPeriod = first.VisitDt.Date;
                    PtInfo.FirstNextVisitByRptPeriod = first.NextVisitDt.Date;
                    PtInfo.SecondVisitByRptPeriod = second.VisitDt.Date;
                    
                    var firstOutcome = validOutcomes.Where(x => x.PatientId == id && x.OutcomeType != GlobalVars.EOF_LFU
                        && x.OutcomeReportDt.Value.Date >= first.VisitDt.Date && x.OutcomeReportDt.Value.Date <= second.VisitDt.Date
                        ).OrderBy(x => x.OutcomeReportDt).FirstOrDefault();
                    
                    // need to check
                    if(firstOutcome != null)
                    {
                        if (first.ArtChangeType == GlobalVars.ART_STOP 
                            && second.ArtDrugCount !=0
                            && firstOutcome.OutcomeReportDt.Value.Date < second.VisitDt.Date)
                        {
                            PtInfo.FirstOutcome = "Stop";
                            PtInfo.FirstOutcomeDt = second.VisitDt;
                        }
                        else if (second.ArtChangeType == GlobalVars.ART_STOP && firstOutcome.OutcomeReportDt.Value.Date < second.VisitDt.Date)
                        {
                            PtInfo.FirstOutcome = "Stop";
                            PtInfo.FirstOutcomeDt = second.VisitDt;
                        }
                        else if (firstOutcome.OutcomeType == GlobalVars.EOF_Death)
                        {
                            PtInfo.FirstOutcome = "Death";
                            PtInfo.FirstOutcomeDt = firstOutcome.OutcomeReportDt;
                        }
                        else if (firstOutcome.OutcomeType == GlobalVars.EOF_TransferOut)
                        {
                            PtInfo.FirstOutcome = "Transferred out";
                            PtInfo.FirstOutcomeDt = firstOutcome.OutcomeReportDt;
                        }
                    }
                    else
                    {
                        if (second.ArtChangeType == GlobalVars.ART_STOP)
                        {
                            PtInfo.FirstOutcome = "Stop";
                            PtInfo.FirstOutcomeDt = second.VisitDt;
                        }
                        else if (first.ArtChangeType == GlobalVars.ART_STOP)
                        {
                            PtInfo.FirstOutcome = "Stop";
                            PtInfo.FirstOutcomeDt = first.VisitDt;
                        }
                    }
                }
                else if(first != null)
                {
                    PtInfo.FirstVisitByRptPeriod = first.VisitDt.Date;
                    PtInfo.FirstNextVisitByRptPeriod = first.NextVisitDt.Date;
                    if (first.ArtChangeType == GlobalVars.ART_STOP)
                    {
                        PtInfo.FirstOutcome = "Stop";
                        PtInfo.FirstOutcomeDt = first.VisitDt;
                    }
                    /*if (outcome.OutcomeReportDt.Value.Date >= first.VisitDt.Date)
                    {
                        if (outcome.OutcomeType == GlobalVars.EOF_Death)
                        {
                            PtInfo.FirstOutcome = "Death";
                            PtInfo.FirstOutcomeDt = outcome.OutcomeReportDt;
                        }
                        else if (outcome.OutcomeType == GlobalVars.EOF_TransferOut)
                        {
                            PtInfo.FirstOutcome = "Transferred out";
                            PtInfo.FirstOutcomeDt = outcome.OutcomeReportDt;
                        }
                    }*/
                }
                #endregion

                #region vl visit
                var vlOrderVisits = allVisits.Where(x => x.PatientId == id
                    && x.VL.HasValue && x.VLResultDt.HasValue
                    && x.VLResultDt.Value.Date >= startDt.Date && x.VLResultDt.Value.Date <= endDt.Date
                    ).ToList();

                int vlCount = 0;
                VisitModel firstHighVlVisit = null;
                VisitModel latestVlVisit = null;

                foreach (var v in vlOrderVisits)
                {
                    vlCount++;

                    var dt = v.VLResultDt.Value;

                    // latest by VLResultDt
                    if (latestVlVisit == null || dt > latestVlVisit.VLResultDt.Value)
                        latestVlVisit = v;

                    // first (earliest) visit where VL >= 1000
                    if (v.VL.Value >= 1000)
                    {
                        if (firstHighVlVisit == null || dt < firstHighVlVisit.VLResultDt.Value)
                            firstHighVlVisit = v;
                    }
                }

                PtInfo.VLCount = vlCount;

                if (firstHighVlVisit != null) 
                {
                    PtInfo.FirstVLOver1000 = firstHighVlVisit.VL;
                    PtInfo.FirstVLOver1000Dt = firstHighVlVisit.VLResultDt;
                }

                if (latestVlVisit != null)
                {
                    PtInfo.VL = latestVlVisit.VL;
                    PtInfo.VLResultDt = latestVlVisit.VLResultDt;
                }

                // after your existing loop that sets firstHighVlVisit...
                VisitModel consequenceVisit = null;
                if (vlCount > 0)
                    if (firstHighVlVisit != null)
                    {
                        var referenceDt = firstHighVlVisit.VLResultDt.Value.AddMonths(6);

                        // If you have a full list of visits for the patient, prefer that:
                        consequenceVisit = allVisits
                            .Where(v => v.PatientId == id && v.VL.HasValue && v.VLResultDt.HasValue
                            && v.VLResultDt.Value.Date > firstHighVlVisit.VLResultDt.Value.Date
                            && v.VLResultDt.Value.Date <= referenceDt.Date) 
                            .OrderByDescending(v => v.VLResultDt)
                            .FirstOrDefault();
                        
                        if(consequenceVisit != null)
                        {
                            PtInfo.ConseqVLOver1000 = consequenceVisit.VL;
                            PtInfo.ConseqVLOver1000Dt = consequenceVisit.VLResultDt;
                        }
                    }

                //switch 4,8
                var switchVisit = allVisits.Where(x => x.PatientId == id
                    && (x.ArtChangeType == GlobalVars.ART_SWITCH || x.ArtChangeType == GlobalVars.ART_RESTART_SWITCH)
                    && x.ArtLine == 2 
                    && x.VisitDt.Date >= startDt.Date).OrderBy(x => x.VisitDt).FirstOrDefault();
                if (switchVisit != null)
                { 
                    PtInfo.ArtSwitchDt = switchVisit.VisitDt;
                }

                #endregion
                ptData.Add(PtInfo);
            }
            return ptData;
        }

        private EWIReportTableModel getReportTableData(List<PatientInfoModel> data)
        {
            var table = new EWIReportTableModel();
            foreach (var pt in data)
            {
                // AV02 Exclude all T/O
                if (!pt.Latest_Status.Equals("Transferred out"))
                {
                    table.group(pt, EWIReportTableModel.AV02, EWIReportTableModel.D);
                    if (pt.Latest_Status.Equals("Death") || pt.Latest_Status.Equals("LFU") || pt.Latest_Status.Equals("Stop"))
                        table.group(pt, EWIReportTableModel.AV02, EWIReportTableModel.N);
                }

                // (AV03,AV06) 6 months of ART acitve pt, outcomes (Death, LFU, Stop, T/O) with 6 months of ART
                if (pt.ArtStartDt.Value.Date.AddMonths(6) <= endDt.Date)
                {
                    if (pt.Latest_Status.Equals("Ongoing") || pt.Latest_Status.Equals("Missing"))
                    {                        
                        table.group(pt, EWIReportTableModel.AV06, EWIReportTableModel.D);
                        if(pt.VL.HasValue)
                        {
                            table.group(pt, EWIReportTableModel.AV03, EWIReportTableModel.D);
                            table.group(pt, EWIReportTableModel.AV06, EWIReportTableModel.N);
                            if (pt.VL.Value < 1000)
                                table.group(pt, EWIReportTableModel.AV03, EWIReportTableModel.N);
                        }
                    }
                    else
                    { // for outcomes
                        if (pt.OutcomeReportDt.Value.Date > pt.ArtStartDt.Value.Date.AddMonths(6))
                        { // count only 6 months of ART
                            table.group(pt, EWIReportTableModel.AV06, EWIReportTableModel.D);
                            if (pt.VL.HasValue)
                            {
                                table.group(pt, EWIReportTableModel.AV03, EWIReportTableModel.D);
                                table.group(pt, EWIReportTableModel.AV06, EWIReportTableModel.N);
                                if (pt.VL.Value < 1000)
                                    table.group(pt, EWIReportTableModel.AV03, EWIReportTableModel.N);
                            }
                        }
                    }
                }

                // AV08 vlOver > 0,art_regimen not like EFV and NPV
                if (pt.CurrentRegimen != null && !pt.CurrentRegimen.Contains("EFV") && !pt.CurrentRegimen.Contains("NPV") && pt.VLCount > 0)
                {
                    table.group(pt, EWIReportTableModel.AV08, EWIReportTableModel.D);
                    if (pt.ConseqVLOver1000.HasValue)
                        table.group(pt, EWIReportTableModel.AV08, EWIReportTableModel.N);
                }

                // AV11
                if(pt.FirstOutcomeDt == null && pt.FirstVisitByRptPeriod != null) 
                {
                    table.group(pt, EWIReportTableModel.AV11, EWIReportTableModel.D);
                    if (pt.SecondVisitByRptPeriod <= pt.FirstNextVisitByRptPeriod.Value.AddDays(3))
                        table.group(pt, EWIReportTableModel.AV11, EWIReportTableModel.N);
                }

                // AV14
                if (pt.FirstOutcomeDt == null && pt.PrevArtLine==1)
                {
                    if(pt.CurrentRegimen != null)
                    if (!pt.CurrentRegimen.Contains("EFV") && !pt.CurrentRegimen.Contains("NPV") && pt.ConseqVLOver1000 >= 1000)
                    {
                        table.group(pt, EWIReportTableModel.AV14, EWIReportTableModel.D);
                        if (pt.ArtSwitchDt.HasValue && pt.ArtSwitchDt.Value.Date < pt.ConseqVLOver1000Dt.Value.Date.AddDays(90))
                            table.group(pt, EWIReportTableModel.AV14, EWIReportTableModel.N);
                    }
                    else if((pt.CurrentRegimen.Contains("EFV") || pt.CurrentRegimen.Contains("NPV")) && pt.FirstVLOver1000 >= 1000){
                        table.group(pt, EWIReportTableModel.AV14, EWIReportTableModel.D);
                        if (pt.ArtSwitchDt.HasValue && pt.ArtSwitchDt.Value.Date < pt.FirstVLOver1000Dt.Value.Date.AddDays(90))
                             table.group(pt, EWIReportTableModel.AV14, EWIReportTableModel.N);
                    }
                }
            }
            return table;
        }

        private bool saveTable(EWIReportTableModel table)
        {
            string templatePath = "./EWI_Yearly.xlsx";
            FileInfo fi = new FileInfo(templatePath);
            if (!File.Exists(templatePath))
                return false;

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using (var p = new ExcelPackage(fi))
            {
                var wb = p.Workbook;
                ExcelWorksheet rp = wb.Worksheets["HIV_EWI"];

                if (GlobalConst.MultipleSite)
                    rp.Cells[1, 2].Value = siteName;
                else
                    rp.Cells[1, 2].Value = GlobalConst.SiteName;

                rp.Cells[2, 2].Value = startDt.ToString(DATE_FORMAT);
                rp.Cells[3, 2].Value = endDt.ToString(DATE_FORMAT);
                

                rp.Cells[13, 4].Value = table.AV02_N.Count;
                addDetailSheet(wb, "AV02_N", table.AV02_N);
                rp.Cells[14, 4].Value = table.AV02_D.Count;
                addDetailSheet(wb, "AV02_D", table.AV02_D);

                rp.Cells[23, 4].Value = table.AV03_N.Count;
                addDetailSheet(wb, "AV03_N", table.AV03_N);
                rp.Cells[24, 4].Value = table.AV03_D.Count;
                addDetailSheet(wb, "AV03_D", table.AV03_D);

                rp.Cells[33, 4].Value = table.AV06_N.Count;
                addDetailSheet(wb, "AV06_N", table.AV06_N);
                rp.Cells[34, 4].Value = table.AV06_D.Count;
                addDetailSheet(wb, "AV06_D", table.AV06_D);

                rp.Cells[43, 4].Value = table.AV08_N.Count;
                addDetailSheet(wb, "AV08_N", table.AV08_N);
                rp.Cells[44, 4].Value = table.AV08_D.Count;
                addDetailSheet(wb, "AV08_D", table.AV08_D);

                rp.Cells[63, 4].Value = table.AV11_N.Count;
                addDetailSheet(wb, "AV11_N", table.AV11_N);
                rp.Cells[64, 4].Value = table.AV11_D.Count;
                addDetailSheet(wb, "AV11_D", table.AV11_D);

                rp.Cells[73, 4].Value = table.AV14_N.Count;
                addDetailSheet(wb, "AV14_N", table.AV14_N);
                rp.Cells[74, 4].Value = table.AV14_D.Count;
                addDetailSheet(wb, "AV14_D", table.AV14_D);

                FileInfo outFile = new FileInfo(outputFileName);
                p.SaveAs(outFile);
            }
            return true;
        }

        private ExcelWorkbook addDetailSheet(ExcelWorkbook wb, string name, List<PatientInfoModel> dList)
        {
            var ws = wb.Worksheets.Add(name);
            ws.Cells[1, 1].Value = "No";
            ws.Cells[1, 2].Value = "ART ID";
            ws.Cells[1, 3].Value = "INGO ID";
            ws.Cells[1, 4].Value = "Site Name";
            ws.Cells[1, 5].Value = "Name";
            ws.Cells[1, 6].Value = "Gender";
            ws.Cells[1, 7].Value = "Age";
            ws.Cells[1, 8].Value = "Art Start Date";
            ws.Cells[1, 9].Value = "Current Regimen";
            ws.Cells[1, 10].Value = "Dosage";
            ws.Cells[1, 11].Value = "Art Line";
            ws.Cells[1, 12].Value = "Previous Regimen";
            ws.Cells[1, 13].Value = "Art Switch Date";
            ws.Cells[1, 14].Value = "Last Visit Date";
            ws.Cells[1, 15].Value = "Next Visit Date";
            ws.Cells[1, 16].Value = "Current Status";
            ws.Cells[1, 17].Value = "Status Update Date";
            ws.Cells[1, 18].Value = "Latest VL Result";
            ws.Cells[1, 19].Value = "Latest VL Result Date";
            ws.Cells[1, 20].Value = "First VL Over 1000";
            ws.Cells[1, 21].Value = "First VL Date";
            ws.Cells[1, 22].Value = "Second VL After First VL Over 1000";
            ws.Cells[1, 23].Value = "Second VL Result Date";

            int counter = 2;
            foreach (var pt in dList)
            {
                ws.Cells[counter, 1].Value = counter - 1;
                ws.Cells[counter, 2].Value = pt.ArtId;
                ws.Cells[counter, 3].Value = pt.IngoId;
                ws.Cells[counter, 4].Value = pt.SiteName;
                ws.Cells[counter, 5].Value = pt.Name;
                ws.Cells[counter, 6].Value = pt.Age;
                ws.Cells[counter, 7].Value = pt.Gender == Male ? "Male" : "Female";
                ws.Cells[counter, 8].Value = pt.ArtStartDt.Value.ToString(DATE_FORMAT);
                ws.Cells[counter, 9].Value = pt.CurrentRegimen;
                ws.Cells[counter, 10].Value = pt.Dosage;
                if(pt.ArtLine != 0)
                {
                    ws.Cells[counter, 11].Value = pt.ArtLine == 1 ? GlobalVars.FirstLineART : pt.ArtLine == 2 ? GlobalVars.SecondLineART : GlobalVars.ThirdLineART;
                }
                ws.Cells[counter, 12].Value = pt.PrevCurrentRegimen;
                if(pt.ArtSwitchDt.HasValue)
                    ws.Cells[counter, 13].Value = pt.ArtSwitchDt.Value.ToString(DATE_FORMAT); ;
                ws.Cells[counter, 14].Value = pt.LastVisitDt.Value.ToString(DATE_FORMAT);
                ws.Cells[counter, 15].Value = pt.NextVisitDt.Value.ToString(DATE_FORMAT);
                ws.Cells[counter, 16].Value = pt.Latest_Status;
                if(pt.OutcomeReportDt.HasValue)
                    ws.Cells[counter, 17].Value = pt.OutcomeReportDt.Value.ToString(DATE_FORMAT);
                ws.Cells[counter, 18].Value = pt.VL;
                if(pt.VLResultDt.HasValue)
                    ws.Cells[counter, 19].Value = pt.VLResultDt.Value.ToString(DATE_FORMAT);
                ws.Cells[counter, 20].Value = pt.FirstVLOver1000;
                if(pt.FirstVLOver1000Dt.HasValue)
                    ws.Cells[counter, 21].Value = pt.FirstVLOver1000Dt.Value.ToString(DATE_FORMAT);
                ws.Cells[counter, 22].Value = pt.ConseqVLOver1000;
                if(pt.ConseqVLOver1000Dt.HasValue)
                    ws.Cells[counter, 23].Value = pt.ConseqVLOver1000Dt.Value.ToString(DATE_FORMAT);
                counter++;
            }

            return wb;
        }
    }
}

