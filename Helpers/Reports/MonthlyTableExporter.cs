using OpenMRSLite.DAL;
using OpenMRSLite.Models.Local;
using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;

namespace OpenMRSLite.Helpers.Reports
{
    public class MonthlyExcelExporter
    {
        private string outputFileName;
        private int month;
        private int year;
        private string siteName;

        public MonthlyExcelExporter(string fileName, int month, int year, string siteName = "")
        {
            this.outputFileName = fileName;
            this.month = month;
            this.year = year;
            this.siteName = siteName;
        }

        public bool save()
        {
            string templatePath = "./MonthlyDataExcel.xlsx";
            FileInfo fi = new FileInfo(templatePath);
            if (!File.Exists(templatePath))
                return false;

            var startDt = new DateTime(this.year, this.month, 1);
            var endDt = new DateTime(startDt.AddMonths(1).Year, startDt.AddMonths(1).Month, 1);
            var db = LocalDb.Instance.db;
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using (var p = new ExcelPackage(fi))
            {
                ExcelWorksheet lv = p.Workbook.Worksheets["LastVisit"];
                var patients = db.Table<PatientModel>().OrderBy(x => x.Name).ToList();
                if (GlobalConst.MultipleSite && !string.IsNullOrEmpty(siteName))
                    patients = patients.Where(x => x.SiteName == siteName).ToList();
                int startRow = 2;
                List<VisitModel> visits = new List<VisitModel>();

                #region Baseline
                for (int i = 0; i < patients.Count; i++)
                {
                    visits.Clear();
                    var patient = patients[i];
                    visits = db.Table<VisitModel>().Where(x => x.PatientId == patient.PatientId && x.VisitDt < endDt)
                        .OrderBy(x => x.VisitDt).ToList();
                    var hists = db.Table<ArtHistoryModel>().Where(x => x.PatientId == patient.PatientId).OrderBy(x => x.ArtStartDt).ToList();
                    var outcomes = db.Table<OutcomeModel>().Where(x => x.PatientId == patient.PatientId && x.OutcomeDt < endDt).OrderBy(x => x.OutcomeDt).ToList();
                    
                    var r = i + startRow;
                    lv.Cells[r, 1].Value = i + 1;
                    lv.Cells[r, 2].Value = patient.SiteName;
                    lv.Cells[r, 3].Value = patient.Name;
                    lv.Cells[r, 4].Value = patient.ArtId;
                    lv.Cells[r, 5].Value = patient.IngoId;
                    lv.Cells[r, 6].Value = patient.DOB;
                    if (patient.DOB < DateTime.Now)
                        lv.Cells[r, 7].Value = new DateTime(DateTime.Now.Subtract(patient.DOB).Ticks).Year;
                    lv.Cells[r, 8].Value = patient.Gender == 1 ? "M" : "F";
                    lv.Cells[r, 9].Value = patient.Township;
                    lv.Cells[r, 10].Value = patient.Address;
                    lv.Cells[r, 11].Value = patient.PatientPhoneNo;

                    if (visits.Count == 0)
                        continue; 

                    var helper = new DailyExcelHelper(patient, visits, hists, outcomes, startDt, endDt);

                    if (patient.TransferInDt.HasValue)
                    {
                        lv.Cells[r, 13].Value = patient.TransferInDt.Value.Date;
                        lv.Cells[r, 14].Value = "N";
                        lv.Cells[r, 15].Value = patient.NameOfPrevClinic;                        
                    }
                    else
                    {
                        lv.Cells[r, 12].Value = visits[0].VisitDt.Date;
                    }                        

                    var artHist = db.Table<ArtHistoryModel>().Where(x => x.PatientId == patient.PatientId)
                        .OrderByDescending(x => x.ArtEndDt).OrderByDescending(x => x.ArtStartDt).FirstOrDefault();
                    if (artHist != null)
                    {
                        var transferReg = transferInRegimen(patient, artHist);
                        if (!string.IsNullOrEmpty(transferReg))
                        {
                            lv.Cells[r, 14].Value = "Y";
                            lv.Cells[r, 15].Value = patient.NameOfPrevClinic;
                            lv.Cells[r, 16].Value = transferReg;
                        }
                    }
                    
                    if (helper.artInitDt.HasValue)
                        lv.Cells[r, 17].Value = helper.artInitDt.Value.Date;

                    if (helper.artInitDt > helper.artStopDt && helper.artStopDt.HasValue)
                    //if ( helper.artStopDt.HasValue)
                        lv.Cells[r, 30].Value = helper.artStopDt.Value.Date;

                    lv.Cells[r, 18].Value = helper.startRegimen;

                    if (!helper.artStopDt.HasValue)
                    {
                        lv.Cells[r, 19].Value = helper.currentRegimen;
                        lv.Cells[r, 20].Value = helper.currentRegimenDose;
                        lv.Cells[r, 21].Value = helper.regimenType;
                    }

                    if (helper.regimenChangeDate.HasValue)
                    {
                        lv.Cells[r, 22].Value = helper.regimenChangeType;
                        lv.Cells[r, 23].Value = helper.regimenChangeDate.Value.Date;
                    }

                    lv.Cells[r, 24].Value = helper.lastVisitDt.Date;
                    lv.Cells[r, 25].Value = helper.lastNvDt.Date;
                    lv.Cells[r, 26].Value = helper.currentStatus;
                    lv.Cells[r, 27].Value = helper.outcome;
                    if (helper.outcomeReportDt.HasValue)
                        lv.Cells[r, 28].Value = helper.outcomeReportDt.Value.Date;

                    lv.Cells[r, 29].Value = patient.NewClinic;

                  
                    if (helper.artRestartDt.HasValue)
                        lv.Cells[r, 31].Value = helper.artRestartDt.Value.Date;

                    lv.Cells[r, 32].Value = helper.Height;
                    lv.Cells[r, 33].Value = helper.Weight;

                    lv.Cells[r, 34].Value = helper.tbStatus;
                    if (helper.mdrTb.HasValue)
                        lv.Cells[r, 35].Value = helper.mdrTb.Value ? "Y" : "N";
                    lv.Cells[r, 36].Value = helper.typeOfTb;
                    lv.Cells[r, 37].Value = helper.tbOutcome;
                    if (helper.tbStartDt.HasValue)
                        lv.Cells[r, 38].Value = helper.tbStartDt.Value.Date;
                    if (helper.tbStopDt.HasValue)
                        lv.Cells[r, 39].Value = helper.tbStopDt.Value.Date;
                    // TB screening
                    lv.Cells[r, 40].Value = helper.tbScreening ? "Y" : "N";
                    // Refer to TB Center
                    if (helper.referTBCenter.HasValue)
                        lv.Cells[r, 41].Value = helper.referTBCenter.Value ? "Y" : "N";
                    // IPT
                    if (helper.iptEvaluationDt.HasValue)
                        lv.Cells[r, 42].Value = helper.iptEvaluationDt.Value.Date;

                    lv.Cells[r, 43].Value = helper.lastVisitIptEligible ? "Y" : "N";

                    lv.Cells[r, 44].Value = helper.iptReason;

                    if (helper.iptStartDt.HasValue)
                        lv.Cells[r, 45].Value = helper.iptStartDt.Value.Date;
                    lv.Cells[r, 46].Value = helper.iptOutcome;
                    if (helper.iptStopDt.HasValue)
                        lv.Cells[r, 47].Value = helper.iptStopDt.Value.Date;

                    lv.Cells[r, 48].Value = helper.CPT ? "Y" : "N";

                    lv.Cells[r, 49].Value = helper.adherence;
                    if (GlobalVars.RiskFactorDict.ContainsKey(patient.RiskFactor))
                    {
                        var riskFxStr = patient.RiskFactor > 0 ? GlobalVars.RiskFactorDict[patient.RiskFactor] : "";
                        riskFxStr += patient.RiskFactor2 > 0 ? GlobalVars.RiskFactorDict[patient.RiskFactor2] : "";
                        lv.Cells[r, 50].Value = riskFxStr;
                    }
                    lv.Cells[r, 51].Value = helper.oi;

                    if (helper.oiTxDt.HasValue)
                        lv.Cells[r, 52].Value = helper.oiTxDt.Value.Date;
                    
                    if (helper.CD4Dt.HasValue)
                        lv.Cells[r, 53].Value = helper.CD4Dt.Value.Date;
                    if (helper.CD4Result.HasValue)
                        lv.Cells[r, 54].Value = helper.CD4Result.Value;
                    if (helper.CD4ResultDt.HasValue)
                        lv.Cells[r, 55].Value = helper.CD4ResultDt.Value;
                    if (helper.vlDt.HasValue)
                        lv.Cells[r, 56].Value = helper.vlDt.Value.Date;
                    if (helper.vlResult.HasValue)
                        lv.Cells[r, 57].Value = helper.vlResult.Value;
                    if (helper.vlResultDt.HasValue)
                        lv.Cells[r, 58].Value = helper.vlResultDt.Value.Date;
                    if (helper.isSupressThisMonth)
                        lv.Cells[r, 59].Value = "Y";
                    lv.Cells[r, 60].Value = helper.vlSupressAfterInit;

                    // HBV, HCV
                    if (helper.HBV.HasValue)
                        lv.Cells[r, 61].Value = helper.HBV.Value == true ? "positive" : "negative";
                    if (helper.HCV.HasValue)
                        lv.Cells[r, 62].Value = helper.HCV.Value == true ? "positive" : "negative";
                }
                #endregion

                //Instead of converting to bytes, you could also use FileInfo
                FileInfo newFi = new FileInfo(outputFileName);
                p.SaveAs(newFi);
            }

            return true;
        }

        private string transferInRegimen(PatientModel pt, ArtHistoryModel hist)
        {
            string regimen = "";
            if ((pt.TransferInDt.HasValue) && (hist.ArtEndDt.HasValue) && (pt.TransferInDt - hist.ArtEndDt).Value.Days < 90)
            {
                regimen = hist.ArtDrug;
            }
            return regimen;
        }
    }
    
    public class DailyExcelHelper
    {
        #region Vars
        public DateTime? artInitDt;
        public string startRegimen;
        public string currentRegimen;
        public string currentRegimenDose;
        public string regimenType;
        public string regimenChangeType;
        public DateTime? regimenChangeDate;
        public DateTime lastVisitDt;
        public DateTime lastNvDt;
        public string outcome;
        public DateTime? outcomeReportDt;
        public DateTime? artStopDt;
        public DateTime? artRestartDt;
        public DateTime? eofDt;
        public string tbStatus;
        public string typeOfTb;
        public bool? mdrTb;
        public DateTime? tbStartDt;
        public DateTime? tbStopDt;
        public string tbOutcome;
        public bool tbScreening;
        public bool? referTBCenter;
        public DateTime? iptEvaluationDt;
        public DateTime? iptEligibleDt;
        public string iptOutcome;
        public DateTime? iptStartDt;
        public DateTime? iptStopDt;
        public string iptReason;
        public string adherence;
        public string riskFactor;
        public DateTime? CD4Dt;
        public int? vlResult;
        public int? CD4Result;
        public DateTime? CD4ResultDt;
        public DateTime? vlDt;
        public DateTime? vlResultDt;
        public bool isSupressThisMonth;
        public int? vlSupressAfterInit;
        public string oi;
        public DateTime? oiTxDt;
        public string currentStatus;
        public bool lastVisitIptEligible;
        public bool? HBV;
        public bool? HCV;
        public bool CPT;
        public Decimal Weight;
        public int Height;

        List<VisitModel> visits;
        List<ArtHistoryModel> hists;
        List<OutcomeModel> outcomes;
        PatientModel pt;
        DateTime startDt;
        DateTime endDt;
        #endregion

        public DailyExcelHelper(PatientModel pt, List<VisitModel> visits, List<ArtHistoryModel> hists, List<OutcomeModel> outcomes, DateTime startDt, DateTime endDt)
        {
            this.visits = visits;
            this.hists = hists;
            this.outcomes = outcomes;
            this.pt = pt;
            this.startDt = startDt;
            this.endDt = endDt;
            analyzeData();
        }

        private void analyzeData()
        {
            bool isArtStarted = false;
            tbScreening = false;
            isSupressThisMonth = false;

            foreach(var hist in hists)
            {
                if (pt.ArtHistoryType == 2 && hist.ArtStartDt.HasValue)  // Earlier ART
                {
                    if (!artInitDt.HasValue)
                    {
                        artInitDt = hist.ArtStartDt.Value;
                        startRegimen = hist.ArtDrug;
                    }
                    else if (artInitDt.Value == hist.ArtStartDt.Value)
                    {
                        startRegimen += $"+{hist.ArtDrug}";
                    }
                    else
                        break;
                }               
            }

            VisitModel lastVisit = null;
            for(int i = 0; i < visits.Count; i++)
            {
                var visit = visits[i];

                Weight = visit.Weight;
                Height = visit.Height;

                if (visit.HBV.HasValue)
                    HBV = visit.HBV.Value;
                if (visit.HCV.HasValue)
                    HCV = visit.HCV.Value;

                if (visit.ArtChangeType == GlobalVars.ART_Tx && !isArtStarted)
                {
                    if (string.IsNullOrEmpty(startRegimen))
                        startRegimen = visit.ArtDrugCombined;
                    
                    currentRegimen = visit.ArtDrugCombined;
                    currentRegimenDose = visit.ArtDosageCombined;
                    if (artInitDt == null)
                        artInitDt = visit.VisitDt;
                    regimenType = visit.ArtLine.ToString();
                    isArtStarted = true;
                }
                else if (visit.ArtChangeType == GlobalVars.ART_Tx || visit.ArtChangeType == GlobalVars.ART_SUB || visit.ArtChangeType == GlobalVars.ART_SWITCH ||
                    visit.ArtChangeType == GlobalVars.ART_RESTART_SUB || visit.ArtChangeType == GlobalVars.ART_RESTART_SWITCH || visit.ArtChangeType == GlobalVars.ART_RESTART)
                {
                    currentRegimen = visit.ArtDrugCombined;
                    currentRegimenDose = visit.ArtDosageCombined;
                    regimenType = visit.ArtLine.ToString();
/*
                    if (visit.ArtDrugName2 != null && visit.ArtDrugName2.Length > 0)
                    {
                        currentRegimen += "+" + visit.ArtDrugName2;
                        currentRegimenDose += "+" + visit.ArtDrugDose2;
                    }*/
                    
                    if (visit.ArtChangeType == GlobalVars.ART_SUB)
                    {
                        regimenChangeType = "Substitute";
                        regimenChangeDate = visit.VisitDt;
                    }
                    else if (visit.ArtChangeType == GlobalVars.ART_SWITCH)
                    {
                        regimenChangeType = "Switch";
                        regimenChangeDate = visit.VisitDt;
                    }
                    else if (visit.ArtChangeType == GlobalVars.ART_RESTART_SUB)
                    {
                        regimenChangeType = "Restart_Substitute";
                        regimenChangeDate = visit.VisitDt;
                    }
                    else if (visit.ArtChangeType == GlobalVars.ART_RESTART_SWITCH)
                    {
                        regimenChangeType = "Restart_Switch";
                        regimenChangeDate = visit.VisitDt;
                    }

                    if (visit.ArtChangeType == GlobalVars.ART_RESTART || visit.ArtChangeType == GlobalVars.ART_RESTART_SUB || 
                        visit.ArtChangeType == GlobalVars.ART_RESTART_SWITCH || visit.ArtChangeType == GlobalVars.ART_RESTART)
                    {
                        artRestartDt = visit.VisitDt;
                        artStopDt = null;
                    }
                }
                else if (visit.ArtChangeType == GlobalVars.ART_STOP)
                {
                    if (!artStopDt.HasValue)
                        artStopDt = visit.VisitDt;
                }
                
                if (visit.VL.HasValue && visit.VL < 1000 && artInitDt.HasValue)
                {
                    vlSupressAfterInit = Math.Abs((visit.VisitDt.Month - artInitDt.Value.Month) + (12 * (visit.VisitDt.Year - artInitDt.Value.Year)));
                }

                if (visit.VL.HasValue)
                {
                    vlResult = visit.VL;
                    vlDt = visit.VLSampleCollectDt;
                    vlResultDt = visit.VLResultDt;
                }
                if (visit.CD4.HasValue)
                {
                    CD4Result = visit.CD4;
                    CD4Dt = visit.CD4SampleCollectDt;
                    CD4ResultDt = visit.CD4ResultDt;
                }
                oi = visit.OI;
                if (visit.OI != null && visit.OI.Length > 0)
                    oiTxDt = visit.VisitDt;

                lastVisit = visit;

                tbStatus = GlobalVars.TbAssessmentDict.ContainsKey(lastVisit.TBStatus) ? GlobalVars.TbAssessmentDict[lastVisit.TBStatus] : GlobalVars.TbAssessmentDict[3];
                if (lastVisit.TBStatus == GlobalVars.TB_NoTB)    // IPT
                {
                    if (lastVisit.IPT2Years.HasValue && lastVisit.IPTLiverDisease.HasValue)
                        iptEvaluationDt = lastVisit.VisitDt;

                    if (lastVisit.IPTEligible.HasValue && lastVisit.IPTEligible.Value)
                        lastVisitIptEligible = true;
                    else
                        lastVisitIptEligible = false;

                    if (lastVisit.IPTDecision.HasValue && lastVisit.IPTDecision.Value)
                    {
                        iptStartDt = lastVisit.IPTStartDt;
                        if (lastVisit.IPTOutcomeDt.HasValue)
                            iptStopDt = lastVisit.IPTOutcomeDt;

                        if (lastVisit.IPTReason > 0 && GlobalVars.IptNoDict.ContainsKey(lastVisit.IPTReason))
                            iptReason = GlobalVars.IptNoDict[lastVisit.IPTReason];

                        if (lastVisit.IPTOutcome > 0 && GlobalVars.IptOutcomeDict.ContainsKey(lastVisit.IPTOutcome))
                            iptOutcome = GlobalVars.IptOutcomeDict[lastVisit.IPTOutcome];
                    }

                    CPT = lastVisit.CPT;

                    if ((lastVisit.TbScreening_Cough.HasValue && lastVisit.TbScreening_Cough.Value) ||
                        (lastVisit.TbScreening_Fever.HasValue && lastVisit.TbScreening_Fever.Value) ||
                        (lastVisit.TbScreening_NoSign.HasValue && lastVisit.TbScreening_NoSign.Value) ||
                        (lastVisit.TbScreening_NtSweat.HasValue && lastVisit.TbScreening_NtSweat.Value) ||
                        (lastVisit.TbScreening_WtLoss.HasValue && lastVisit.TbScreening_WtLoss.Value))
                        tbScreening = true;
                }
                else if (lastVisit.TBStatus == GlobalVars.TB_TB)   // TB Tx
                {
                    if (GlobalVars.TbClassificationDict.ContainsKey(lastVisit.TbClassification))
                        typeOfTb = GlobalVars.TbClassificationDict[lastVisit.TbClassification];
                    if (GlobalVars.TbOutcomeDict.ContainsKey(lastVisit.TbOutcome))
                        tbOutcome = GlobalVars.TbOutcomeDict[lastVisit.TbOutcome];
                    tbStartDt = lastVisit.TbStartDt;
                    tbStopDt = lastVisit.TbStopDt;
                }
            }

            if (lastVisit.TBStatus == GlobalVars.TB_NoTB && lastVisit.ReferTB.HasValue)
            {
                referTBCenter = lastVisit.ReferTB.Value;
            }
            else if (lastVisit.TBStatus == GlobalVars.TB_TB)
            {
                mdrTb = lastVisit.MdrTb;
            }
            switch(lastVisit.ARTAdherence)
            {
                case 1:
                    adherence = ">95%";
                    break;
                case 2:
                    adherence = "80-95%";
                    break;
                case 3:
                    adherence = "<80%";
                    break;
            }


            // Check Current Status
            //TODO
            var today = DateTime.Today;
            if (lastVisit.NextVisitDt > endDt || lastVisit.NextVisitDt >= today)
            {
                currentStatus = "Ongoing";
            }
            else
            {
                if (lastVisit.NextVisitDt.AddDays(GlobalVars.LFU_COUNT+1) < endDt)
                    currentStatus = "Loss to Follow-up";
                else
                {
                    if (lastVisit.NextVisitDt.AddDays(GlobalVars.LFU_COUNT+1) >= endDt)
                    {
                        currentStatus = "Missing";
                    }
                }
            }
            //var nextVisit = AllVisits.Where(x => x.VisitDt > lastVisit.VisitDt).OrderByDescending(x => x.VisitDt).FirstOrDefault();


            lastVisitDt = lastVisit.VisitDt;
            lastNvDt = lastVisit.NextVisitDt;

            //TODO            
            if (outcomes.Count > 0)
            {
                var lastOutcome = outcomes.Last();
                if (lastOutcome.OutcomeDt.HasValue && lastOutcome.OutcomeDt.Value >= lastVisit.VisitDt)
                {
                    currentStatus = GlobalVars.OutcomeTypeDict[lastOutcome.OutcomeType];
                    outcome = GlobalVars.OutcomeTypeDict[lastOutcome.OutcomeType];
                    outcomeReportDt = lastOutcome.OutcomeReportDt;
                    eofDt = lastOutcome.OutcomeDt;
                }
            }
        }
    }
}
