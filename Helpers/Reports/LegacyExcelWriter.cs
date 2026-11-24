using OpenMRSLite.DAL;
using OpenMRSLite.Models.Local;
using OfficeOpenXml;
using System.IO;
using System.Linq;
using OpenMRSLite.Helpers;

namespace OpenMRSLite.Helpers.Reports
{
    public class LegacyExcelWriter
    {
        private string outputFileName;
        private string siteName;
        
        public LegacyExcelWriter(string fileName, string siteName = "")
        {
            this.outputFileName = fileName;
            this.siteName = siteName;
        }

        public bool save()
        {
            string templatePath = "./LegacyDataExcel.xlsm";
            FileInfo fi = new FileInfo(templatePath);
            if (!File.Exists(templatePath))
                return false;

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using (var p = new ExcelPackage(fi))
            {
                var db = LocalDb.Instance.db;
                ExcelWorksheet bl = p.Workbook.Worksheets["Baseline"];
                ExcelWorksheet vw = p.Workbook.Worksheets["Visit-wise"];
                var patients = db.Table<PatientModel>().OrderBy(x => x.ArtId).ToList();
                if (GlobalConst.MultipleSite && !string.IsNullOrEmpty(siteName))
                    patients = patients.Where(x => x.SiteName == siteName).ToList();
                int startRow = 2;      // visit starting row
                #region Baseline
                for (int i = 0; i < patients.Count; i++)
                {
                    var patient = patients[i];
                    var visits = db.Table<VisitModel>().Where(x => x.PatientId == patient.PatientId)
                        .OrderBy(x => x.VisitDt).ToList();
                    var outcomes = db.Table<OutcomeModel>().Where(x => x.PatientId == patient.PatientId)
                        .OrderBy(x => x.OutcomeDt).ToList();

                    if (visits.Count == 0)
                        continue;
                    var r = i + 2;
                    bl.Cells[r, 1].Value = patient.SiteName;
                    bl.Cells[r, 2].Value = patient.Name;
                    bl.Cells[r, 3].Value = patient.DOB;
                    bl.Cells[r, 4].Value = patient.Gender == 1 ? "M" : "F";
                    bl.Cells[r, 6].Value = patient.ArtId;
                    bl.Cells[r, 7].Value = patient.IngoId;
                    bl.Cells[r, 8].Value = patient.IngoName;
                    bl.Cells[r, 9].Value = patient.PatientPhoneNo;
                    bl.Cells[r, 10].Value = patient.Address;
                    bl.Cells[r, 11].Value = patient.Township;
                    bl.Cells[r, 12].Value = patient.SupporterName;
                    bl.Cells[r, 13].Value = patient.SupporterPhoneNo;
                    bl.Cells[r, 14].Value = patient.HIVTestDt;
                    bl.Cells[r, 15].Value = patient.HIVTestPlace;
                    if (patient.EntryPoint > 0)
                        bl.Cells[r, 16].Value = GlobalVars.EntryPointsDict[patient.EntryPoint];
                    bl.Cells[r, 17].Value = patient.NameOfPrevClinic;
                    bl.Cells[r, 18].Value = patient.TransferInDt;
                    bl.Cells[r, 19].Value = visits[0].VisitDt;
                    bl.Cells[r, 20].Value = patient.Literate ? GlobalVars.YES : GlobalVars.NO;
                    if (patient.MaritalStatus > 0)
                        bl.Cells[r, 21].Value = GlobalVars.MaritalDict[patient.MaritalStatus];
                    if (patient.RiskFactor > 0)
                        bl.Cells[r, 22].Value = GlobalVars.RiskFactorDict[patient.RiskFactor];
                    bl.Cells[r, 23].Value = patient.SubTherapy ? GlobalVars.YES: GlobalVars.NO;
                    bl.Cells[r, 24].Value = patient.TypeOfSub;
                    bl.Cells[r, 25].Value = patient.ArtBefore ? GlobalVars.YES: GlobalVars.NO;
                    // only there is previous ART history
                    if (patient.ArtBefore)
                    {
                        var artHistories = db.Table<ArtHistoryModel>().Where(x => x.PatientId == patient.PatientId)
                            .OrderBy(x => x.ArtStartDt).ToList();
                        if (artHistories.Count > 0)
                        {
                            var hist = artHistories[0];
                            if (GlobalVars.PrevArtTypeDict.ContainsKey(patient.ArtHistoryType))
                                bl.Cells[r, 26].Value = GlobalVars.PrevArtTypeDict[patient.ArtHistoryType];
                            if (GlobalVars.PrevArtPlaceDict.ContainsKey(hist.ArtPlace))
                                bl.Cells[r, 27].Value = GlobalVars.PrevArtPlaceDict[hist.ArtPlace];
                            bl.Cells[r, 28].Value = hist.ArtDrug;

                            if (hist.ArtStartDt.HasValue && hist.ArtEndDt.HasValue)
                                bl.Cells[r, 29].Value = DateTimeHelper.MonthDifference(hist.ArtEndDt.Value, hist.ArtStartDt.Value);
                            bl.Cells[r, 32].Value = hist.ArtStartDt;
                            bl.Cells[r, 33].Value = hist.ArtEndDt;
                        }

                        if (artHistories.Count > 1)
                        {
                            var hist = artHistories[1];
                            if (GlobalVars.PrevArtPlaceDict.ContainsKey(hist.ArtPlace))
                                bl.Cells[r, 34].Value = GlobalVars.PrevArtPlaceDict[hist.ArtPlace];
                            bl.Cells[r, 35].Value = hist.ArtDrug;

                            if (hist.ArtStartDt.HasValue && hist.ArtEndDt.HasValue)
                                bl.Cells[r, 36].Value = DateTimeHelper.MonthDifference(hist.ArtEndDt.Value, hist.ArtStartDt.Value);
                            bl.Cells[r, 37].Value = hist.ArtStartDt;
                            bl.Cells[r, 38].Value = hist.ArtEndDt;
                        }

                        if (artHistories.Count > 2)
                        {
                            var hist = artHistories[2];
                            if (GlobalVars.PrevArtPlaceDict.ContainsKey(hist.ArtPlace))
                                bl.Cells[r, 39].Value = GlobalVars.PrevArtPlaceDict[hist.ArtPlace];
                            bl.Cells[r, 40].Value = hist.ArtDrug;

                            if (hist.ArtStartDt.HasValue && hist.ArtEndDt.HasValue)
                                bl.Cells[r, 41].Value = DateTimeHelper.MonthDifference(hist.ArtEndDt.Value, hist.ArtStartDt.Value);
                            bl.Cells[r, 42].Value = hist.ArtStartDt;
                            bl.Cells[r, 43].Value = hist.ArtEndDt;
                        }

                        if (artHistories.Count > 3)
                        {
                            var hist = artHistories[3];
                            if (GlobalVars.PrevArtPlaceDict.ContainsKey(hist.ArtPlace))
                                bl.Cells[r, 44].Value = GlobalVars.PrevArtPlaceDict[hist.ArtPlace];
                            bl.Cells[r, 45].Value = hist.ArtDrug;

                            if (hist.ArtStartDt.HasValue && hist.ArtEndDt.HasValue)
                                bl.Cells[r, 46].Value = DateTimeHelper.MonthDifference(hist.ArtEndDt.Value, hist.ArtStartDt.Value);
                            bl.Cells[r, 47].Value = hist.ArtStartDt;
                            bl.Cells[r, 48].Value = hist.ArtEndDt;
                        }

                        if (artHistories.Count > 4)
                        {
                            var hist = artHistories[4];
                            if (GlobalVars.PrevArtPlaceDict.ContainsKey(hist.ArtPlace))
                                bl.Cells[r, 49].Value = GlobalVars.PrevArtPlaceDict[hist.ArtPlace];
                            bl.Cells[r, 50].Value = hist.ArtDrug;

                            if (hist.ArtStartDt.HasValue && hist.ArtEndDt.HasValue)
                                bl.Cells[r, 51].Value = DateTimeHelper.MonthDifference(hist.ArtEndDt.Value, hist.ArtStartDt.Value);
                            bl.Cells[r, 52].Value = hist.ArtStartDt;
                            bl.Cells[r, 53].Value = hist.ArtEndDt;
                        }
                    }

                    bl.Cells[r, 30].Value = patient.Employed ? GlobalVars.YES : GlobalVars.NO;
                    if (patient.Alcoholism > 0 && GlobalVars.AlcoholismConceptDict.ContainsKey(patient.Alcoholism))
                        bl.Cells[r, 31].Value = GlobalVars.AlcoholismConceptDict[patient.Alcoholism];

                    #region Visit-wise
                    bool isTBTx = false;
                    bool isInitiate = false;
                    bool isArtStarted = false;
                    
                    for(int j = 0; j < visits.Count; j++)
                    {
                        var visit = visits[j];
                        var v = startRow + j;
                        vw.Cells[v, 2].Value = patient.ArtId;
                        vw.Cells[v, 3].Value = patient.IngoId;
                        vw.Cells[v, 4].Value = visit.VisitDt;
                        vw.Cells[v, 5].Value = visit.ArtDrugCombined;
                        vw.Cells[v, 6].Value = visit.ArtDosageCombined;
                        vw.Cells[v, 7].Value = (int)(visit.NextVisitDt - visit.VisitDt).TotalDays;
                        vw.Cells[v, 8].Value = visit.CD4.HasValue ? visit.CD4.ToString() : "";
                        vw.Cells[v, 9].Value = visit.VL.HasValue ? visit.VL.ToString() : "";
                        
                        // ART initiate date
                        if (patient.ArtStartDt.HasValue)
                        {
                            vw.Cells[v, 10].Value = patient.ArtStartDt;
                            isInitiate = true;
                            isArtStarted = true;
                        }
                        
                        // TB 11 - 20
                        if (visit.TBStatus == GlobalVars.TB_TB)
                        {
                            // There is TB
                            isTBTx = true;
                            vw.Cells[v, 11].Value = "True";
                            if (GlobalVars.TbClassificationConceptDict.ContainsKey(visit.TbClassification))
                                vw.Cells[v, 12].Value = GlobalVars.TbClassificationConceptDict[visit.TbClassification];
                            if (visit.TbStartDt.HasValue)
                                vw.Cells[v, 14].Value = visit.TbStartDt.Value;
                            vw.Cells[v, 15].Value = visit.TbTownship;
                            vw.Cells[v, 16].Value = visit.TbClinic;
                            vw.Cells[v, 17].Value = visit.TbNumber;
                            if (GlobalVars.TbRegimenConceptDict.ContainsKey(visit.TbRegimen))
                                vw.Cells[v, 18].Value = GlobalVars.TbRegimenConceptDict[visit.TbRegimen];

                            // There is TB and Outcome
                            if (visit.TbOutcome > 0 && visit.TbStopDt.HasValue)
                            {
                                vw.Cells[v - 1, 19].Value = GlobalVars.TbOutcomeConceptDict[visit.TbOutcome];
                                vw.Cells[v - 1, 20].Value = visit.TbStopDt.Value;
                            }
                        }

                        if ((patient.CurrentStatus == GlobalVars.STATUS_DEATH || patient.CurrentStatus == GlobalVars.STATUS_TOUT) && outcomes.Count > 0)
                        {
                            var lastOutcome = outcomes.Last();
                            vw.Cells[v, 21].Value = GlobalVars.OutcomeTypeDict[lastOutcome.OutcomeType];
                            vw.Cells[v, 22].Value = lastOutcome.OutcomeDt;
                            vw.Cells[v, 23].Value = lastOutcome.NewClinic;
                        }
                        // Stop & Reason
                        // 5 - Stop, 6 - Restart
                        if (isArtStarted && visit.ArtChangeType == GlobalVars.ART_STOP)
                        {
                            vw.Cells[v, 24].Value = visit.VisitDt;
                            if (GlobalVars.ArtStopReasonDict.ContainsKey(visit.ArtReason))
                                vw.Cells[v, 25].Value = GlobalVars.ArtStopReasonDict[visit.ArtReason];
                            else
                                vw.Cells[v, 25].Value = GlobalVars.ArtStopReasonDict[1];
                        }
                        vw.Cells[v, 26].Value = visit.Weight;
                        vw.Cells[v, 27].Value = visit.Height;
                        vw.Cells[v, 28].Value = visit.OI;
                        vw.Cells[v, 30].Value = visit.WHOStage;
                        vw.Cells[v, 31].Value = visit.ARTSideEffects;
                        if (visit.ARTAdherence == 1)
                        {
                            vw.Cells[v, 32].Value = ">95%";
                        } else if (visit.ARTAdherence == 2)
                        {
                            vw.Cells[v, 32].Value = "80-95%";
                        } else  if (visit.ARTAdherence == 3)
                        {
                            vw.Cells[v, 32].Value = "<80%";
                        }
                        vw.Cells[v, 33].Value = visit.NextVisitDt;
                        vw.Cells[v, 34].Value = visit.CPT ? GlobalVars.CTX.ToString() : "";

                        // Switch & Substitute
                        // 3 - Sub, 4 - Switch
                        if (isArtStarted && (visit.ArtChangeType == GlobalVars.ART_SUB || visit.ArtChangeType == GlobalVars.ART_SWITCH))
                        {
                            if (visit.ArtChangeType == GlobalVars.ART_SUB)
                            {
                                if (GlobalVars.ArtSubReasonDict.ContainsKey(visit.ArtReason))
                                    vw.Cells[v, 36].Value = GlobalVars.ArtSubReasonDict[visit.ArtReason];
                                else
                                    vw.Cells[v, 36].Value = GlobalVars.ArtSubReasonDict[1];
                            }                               
                                
                            if (visit.ArtChangeType == GlobalVars.ART_SWITCH)
                            {
                                if (GlobalVars.ArtSwitchReasonDict.ContainsKey(visit.ArtReason))
                                    vw.Cells[v, 36].Value = GlobalVars.ArtSwitchReasonDict[visit.ArtReason];
                                else
                                    vw.Cells[v, 36].Value = GlobalVars.ArtSwitchReasonDict[1];
                            }
                                

                            vw.Cells[v, 37].Value = visit.VisitDt;
                        }

                        vw.Cells[v, 38].Value = visit.Hb.HasValue ? visit.Hb.ToString() : "";
                        vw.Cells[v, 39].Value = visit.ALT.HasValue ? visit.ALT.ToString() : "";
                        vw.Cells[v, 40].Value = visit.TLC.HasValue ? visit.TLC.ToString() : "";
                        vw.Cells[v, 41].Value = visit.Cr.HasValue ? visit.Cr.ToString() : "";
                        vw.Cells[v, 43].Value = visit.Pregnancy ? GlobalVars.YES : GlobalVars.NO;
                        if (visit.FamilyPlanning > 0)
                            vw.Cells[v, 44].Value = GlobalVars.FPConceptDict[visit.FamilyPlanning];

                        if (visit.HCV.HasValue)
                            bl.Cells[r, 54].Value = visit.HCV.Value ? "Yes" : "No";
                        if (visit.HBV.HasValue)
                            bl.Cells[r, 55].Value = visit.HBV.Value ? "Yes" : "No";
                    }
                    startRow += visits.Count;
                    #endregion
                }

                //Instead of converting to bytes, you could also use FileInfo
                FileInfo newFi = new FileInfo(outputFileName);
                p.SaveAs(newFi);
                #endregion
            }
            return true;
        }        
    }
}
