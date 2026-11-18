using OfficeOpenXml;
using OpenMRSLite.DAL;
using OpenMRSLite.Models.Local;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace OpenMRSLite.Helpers.PSI
{
    public class PsiExcelWriter
    {
        private string outputFileName;
        private string siteName;
        public const string DATE_FORMAT = "dd-MMM-yyyy";

        public PsiExcelWriter(string fileName, string siteName = "")
        {
            this.outputFileName = fileName;
            this.siteName = siteName;
        }

        public void GenerateExport()
        {
            try
            {
                ExportPsiData exportData = GetAllPatientList();
                SaveToExcel(exportData);
                MessageBox.Show("PSI Export Excel is successfully exported.", "OpenMRS Export");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "PSI Export Excel Error");
            }
        }

        private ExportPsiData GetAllPatientList()
        {
            ExportPsiData exportData = new ExportPsiData();
            var db = LocalDb.Instance.db;
            try
            {
                var allPatients = db.Table<PatientModel>().ToList();
                if (GlobalConst.MultipleSite && !string.IsNullOrEmpty(siteName))
                    allPatients = allPatients.Where(x => x.SiteName == siteName).ToList();
                var allOutcomes = db.Table<OutcomeModel>().ToList();
                var allArtHistories = db.Table<ArtHistoryModel>().ToList();
                
                var validVisits = db.Table<VisitModel>().ToList();
                var oldPatients = validVisits.Select(x => x.PatientId).Distinct().ToList();

                var validPatients = allPatients.Where(x => oldPatients.Contains(x.PatientId.Value)).OrderBy(x=>x.Name).ToList();

                foreach (var p in validPatients)
                {
                    var preArt = string.Empty;
                    var preArtDose = string.Empty;

                    #region Patients
                    PsiPatientModel pt = new PsiPatientModel();
                    pt.psiPatientId = p.IngoId;
                    pt.NapId = p.ArtId;
                    pt.patientname = p.Name;
                    pt.age = (DateTime.Now.Year - p.DOB.Year);
                    pt.sex = p.Gender == 1 ? "Male" : "Female";

                    if (GlobalVars.PsiRevRiskFactorDict.ContainsKey(p.RiskFactor))
                        pt.riskfactor = GlobalVars.PsiRevRiskFactorDict[p.RiskFactor];

                    pt.ArtClinicName = p.NameOfPrevClinic;
                    pt.phone = p.PatientPhoneNo;
                    pt.address = p.Address;
                    pt.initialRegimen = p.ArtStartRegimen;
                    if(p.HIVTestDt.HasValue)
                    {
                        pt.HivTestDt = p.HIVTestDt.Value;
                    }
                    pt.ArtIn = p.ArtBefore;
                    pt.ArtInitDt = p.ArtStartDt;

                    if (pt.ArtIn)
                    {
                        pt.ArtInStr = p.NameOfPrevClinic;
                    } 
                    else
                    {
                        pt.ArtInStr = "no";
                        pt.PreArtInStr = p.NameOfPrevClinic;
                    }
                    exportData.PatientList.Add(pt);
                    #endregion

                    var artHistory = allArtHistories.Where(x => x.PatientId == p.PatientId).OrderBy(x=> x.ArtStartDt).ToList();
                    var visitsWithPateint = validVisits.Where(x => x.PatientId == p.PatientId).OrderBy(x => x.VisitDt).ToList();
                    foreach(var v in visitsWithPateint)
                    {
                        PsiVisitModel vt = new PsiVisitModel();
                        #region ART history
                        if(v.VisitDt == visitsWithPateint.First().VisitDt)
                        foreach (var hty in artHistory)
                        {
                            if (hty.ArtStartDt.HasValue && hty.ArtStartDt.Value.Date <= v.VisitDt.Date)
                            {
                                preArt = hty.ArtDrug;
                                preArtDose = hty.ArtDosage;

                                PsiArtStatusModel artSt = new PsiArtStatusModel();
                                artSt.psiPatientId = p.IngoId;
                                if (hty.ArtStartDt.HasValue) artSt.statusDate = hty.ArtStartDt.Value;

                                if (hty.ArtLine == 1) artSt.status = GlobalVars.PsiARTStatus_Original;
                                else if (hty.ArtLine == 2) artSt.status = GlobalVars.PsiARTStatus_Swithch;

                                if (hty.ArtDrug == "TDF/3TC/EFV" && hty.ArtDosage == "300/300/400")
                                {
                                    artSt.statusDetail = "1c. TDF/3TC/EFV (400 mg)";
                                }
                                else if (ARTRegimenHelper.PsiRevArtCommentMap.ContainsKey(hty.ArtDrug))
                                {
                                    artSt.statusDetail = ARTRegimenHelper.PsiRevArtCommentMap[hty.ArtDrug];
                                }
                                exportData.ArtStatusList.Add(artSt);
                            }
                        }

                        if (pt.PreArtIn)
                        {
                            //"patient on pre ART"
                        }

                        if (v.ArtDrugCombined != "" && v.ArtDosageCombined != ""
                            && preArt != v.ArtDrugCombined && preArtDose != v.ArtDosageCombined)
                        {
                            preArt = v.ArtDrugCombined;
                            preArtDose = v.ArtDosageCombined;

                            PsiArtStatusModel artSt = new PsiArtStatusModel();
                            artSt.psiPatientId = p.IngoId;
                            artSt.statusDate = v.VisitDt;

                            if (v.ArtLine == 1) artSt.status = GlobalVars.PsiARTStatus_Original;
                            else if (v.ArtLine == 2) artSt.status = GlobalVars.PsiARTStatus_Swithch;

                            
                            if (ARTRegimenHelper.PsiRevArtCommentMap.ContainsKey(v.ArtDrugCombined))
                            {
                                artSt.statusDetail = ARTRegimenHelper.PsiRevArtCommentMap[v.ArtDrugCombined];
                                if (v.ArtDrugCombined == GlobalVars.TLE && v.ArtDosageCombined == "300/300/400")
                                {
                                    artSt.statusDetail = "1c. TDF/3TC/EFV (400 mg)";
                                }
                            }
                            exportData.ArtStatusList.Add(artSt);
                        }
                        #endregion

                        vt.psiPatientId = p.IngoId;
                        vt.lastVisitDate = v.VisitDt;
                        vt.nextVisitDate = v.NextVisitDt;
                        vt.weight = v.Weight;
                        if (vt.cpt.HasValue && vt.cpt != null) vt.cptStr = vt.cpt.Value == true ? "TRUE" : "FALSE";

                        if (v.TBStatus == GlobalVars.TB_TB) vt.tbStatus = GlobalVars.PSI_TB_RX;
                        else if (v.TBStatus == GlobalVars.TB_NoTB)
                        {
                            vt.tbStatus = GlobalVars.PSI_TB_NOSIGNS;
                        } else vt.tbStatus = GlobalVars.PSI_TB_ND;

                        if (v.TbStartDt.HasValue) vt.tbDiagnosisDt = v.TbStartDt;

                        if (v.IPTLiverDisease.HasValue && v.IPTLiverDisease.Value)
                            vt.tptEvalution = GlobalVars.PSI_TPTEval_ALCOHOLUSE;
                        else if (v.IPTEligible.HasValue && !v.IPTEligible.Value)
                            vt.tptEvalution = GlobalVars.PSI_TPTEval_ELIGIBLE_NO;
                        else if (v.IPTEligible.HasValue && v.IPTEligible.Value)
                        {
                            vt.tptEvalution = GlobalVars.PSI_TPTEval_ELIGIBLE_YES;
                        }

                        if (v.IPTDecision.HasValue && v.IPTDecision.Value) vt.tptDecision = v.IPTDecision.Value;

                        if (v.IPTStartDt.HasValue) vt.tptFirstVisitYr = v.IPTStartDt.Value.Year;

                        if (v.IPTReason == 1) vt.tptReason = "6.Patient Decision";
                        else if (v.IPTReason == 2) vt.tptReason = "5. Patient needs additional counselling";
                        else if (v.IPTReason == 3) vt.tptReason = "10. Other Reasons";

                        if (v.IPTOutcome == 2) vt.tptOutcome = "Complete TX >= 6 Months";
                        else if (v.IPTOutcome == 3) vt.tptOutcome = "Incomplete TX";
                        else if (v.IPTOutcome == 6) vt.tptOutcome = "Transfer out during TPT";

                        if (v.IPTOutcomeDt.HasValue) vt.note = String.Concat(v.IPTOutcomeDt.Value.Date, " IPT");

                        if (v.ARTAdherence == 1)
                        {
                            vt.adherence = GlobalVars.AD_95;
                        }
                        else if (v.ARTAdherence == 2)
                        {
                            vt.adherence = GlobalVars.AD_8095;
                        }
                        else if (v.ARTAdherence == 3)
                        {
                            vt.adherence = GlobalVars.AD_80;
                        }

                        if (GlobalVars.PsiRevWhoDict.ContainsKey(v.WHOStage)) vt.who = GlobalVars.PsiRevWhoDict[v.WHOStage];

                        #region TB
                        PsiTBModel psiTB = new PsiTBModel();
                        if (v.TbStartDt.HasValue && psiTB.tbStartDate != v.TbStartDt.Value)
                        {
                            
                            psiTB.psiPatientId = p.IngoId;
                            psiTB.tbStartDate = v.TbStartDt.Value;
                            psiTB.tbCode = v.TbNumber;
                            if(v.TbRegimen == 1) psiTB.tbDescription = "IR";
                            if (v.TbRegimen == 2) psiTB.tbDescription = "RRIP";

                            if (v.TbOutcome == 2) psiTB.tbOUtcomeStatus = "Completed";
                            else if (v.TbOutcome == 5) psiTB.tbOUtcomeStatus = "LTFU";
                            psiTB.tbOutcomeDt = v.TbStopDt;
                            exportData.TBList.Add(psiTB);
                        }
                        #endregion

                        #region OI
                        if (v.OI != null)
                        {
                            PsiOIModel newOI = new PsiOIModel();
                            if (v.OI.IndexOf("|") > 0)
                            {
                                var OiList = v.OI.Split('|');
                                List<string> newOiList = new List<string>();
                                foreach (var oi in OiList)
                                {
                                    vt.oiStr = "TRUE";
                                    if (GlobalVars.oiDcit.ContainsKey(oi))
                                    {
                                        if (GlobalVars.oiDcit[oi] == "Other")
                                        {
                                            newOiList.Add(v.OiOther);
                                        }
                                        else newOiList.Add(GlobalVars.oiDcit[oi]);
                                    }
                                }
                                newOI.psiPatientId = p.IngoId;
                                newOI.oi = String.Join("|", newOiList);
                                newOI.oiDate = vt.lastVisitDate;
                            }
                            else
                            {
                                if (v.OI == "Other")
                                {
                                    vt.oiStr = "TRUE";
                                    newOI.psiPatientId = p.IngoId;
                                    newOI.oi = v.OiOther;
                                    newOI.oiDate = vt.lastVisitDate;
                                }
                                else if (GlobalVars.oiDcit.ContainsKey(v.OI))
                                {
                                    vt.oiStr = "TRUE";
                                    newOI.psiPatientId = p.IngoId;
                                    newOI.oi = GlobalVars.oiDcit[v.OI];
                                    newOI.oiDate = vt.lastVisitDate;
                                }
                            }
                            exportData.OIList.Add(newOI);
                        }
                        #endregion

                        #region Lab
                        if (v.VLResultDt != null && v.VLResultDt.HasValue)
                        {
                            PsiLabModel vl = new PsiLabModel();
                            vl.psiPatientId = p.IngoId;
                            vl.lab = GlobalVars.PSI_VL;
                            if (v.VL == GlobalVars.UNDETECTED) vl.result = "TND";
                            else if (v.VL == 19) vl.result = "<20 for Plasma";
                            else if (v.VL == 999) vl.result = "<1000 copies/ml";
                            else if (v.VL == 1001) vl.result = ">=1000 copies/ml";
                            else if (v.VL != null) vl.result = v.VL.ToString();
                            if (v.VLReason != null && v.VLReason.HasValue && GlobalVars.PsiRevVLReason.ContainsKey(v.VLReason.Value))
                            {
                                vl.vlReason = GlobalVars.PsiRevVLReason[v.VLReason.Value];
                            }
                            if (v.Specimentype != null && v.Specimentype.HasValue)
                            {
                                if (v.Specimentype == 163638) vl.specimenType = "DBS";
                                else if (v.Specimentype == 163636) vl.specimenType = "Plasma";
                            }
                            vl.specimenDate = v.VLSampleCollectDt;
                            vl.labDate = v.VLResultDt ?? v.VisitDt;
                            exportData.LabList.Add(vl);
                        }

                        if (v.CD4 != null && v.CD4.HasValue)
                        {
                            PsiLabModel cd4 = new PsiLabModel();
                            cd4.psiPatientId = p.IngoId;
                            cd4.lab = GlobalVars.PSI_CD4;
                            cd4.result = v.CD4.ToString();
                            cd4.labDate = v.CD4ResultDt ?? v.VisitDt;
                            exportData.LabList.Add(cd4);
                        }

                        if (v.Cr != null && v.Cr.HasValue)
                        {
                            PsiLabModel cr = new PsiLabModel();
                            cr.psiPatientId = p.IngoId;
                            cr.lab = GlobalVars.PSI_CR;
                            cr.result = v.Cr.ToString();
                            cr.labDate = v.VisitDt;
                            exportData.LabList.Add(cr);
                        }

                        if (v.HBV.HasValue)
                        {
                            PsiLabModel hbv = new PsiLabModel();
                            hbv.psiPatientId = p.IngoId;
                            if (v.HBV.Value) hbv.lab = GlobalVars.PSI_HBV_R;
                            else if (!v.HBV.Value) hbv.lab = GlobalVars.PSI_HBV_NR;
                            hbv.labDate = v.HBVResultDt ?? v.VisitDt;
                            exportData.LabList.Add(hbv);
                        }

                        if (v.HCV.HasValue)
                        {
                            PsiLabModel hcv = new PsiLabModel();
                            hcv.psiPatientId = p.IngoId;
                            if (v.HCV.Value) hcv.lab = GlobalVars.PSI_HCV_R;
                            else if (!v.HCV.Value) hcv.lab = GlobalVars.PSI_HCV_NR;
                            hcv.labDate = v.HCVResultDt ?? v.VisitDt;
                            exportData.LabList.Add(hcv);
                        }
                        #endregion

                        exportData.VisitList.Add(vt);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Get Patient List In Catch: " + ex.Message);
                return exportData;
            }
            return exportData;
        }

        public bool SaveToExcel(ExportPsiData exportData)
        {
            string templatePath = "./PSI_Data_Export.xlsx";
            FileInfo fi = new FileInfo(templatePath);
            if (!File.Exists(templatePath))
                return false;

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using (var p = new ExcelPackage(fi))
            {
                var db = LocalDb.Instance.db;
                ExcelWorksheet ptWs = p.Workbook.Worksheets["Patient"];
                ExcelWorksheet artWs = p.Workbook.Worksheets["ART_Status"];
                //ExcelWorksheet clWs = p.Workbook.Worksheets["ClientStatus"];
                ExcelWorksheet labWs = p.Workbook.Worksheets["Lab"];
                ExcelWorksheet vtWs = p.Workbook.Worksheets["Visit"];
                ExcelWorksheet oiWs = p.Workbook.Worksheets["OI"];
                ExcelWorksheet tbWs = p.Workbook.Worksheets["TB"];

                #region Patients
                for (int i = 0; i < exportData.PatientList.Count; i++)
                {
                    var patient = exportData.PatientList[i];
                    var r = i + 2; 
                    var col = 1;
                    ptWs.Cells[r, col++].Value = patient.psiPatientId;
                    ptWs.Cells[r, col++].Value = patient.NapId;
                    ptWs.Cells[r, col++].Value = patient.patientname;
                    ptWs.Cells[r, col++].Value = patient.age;
                    ptWs.Cells[r, col++].Value = patient.sex;
                    ptWs.Cells[r, col++].Value = patient.riskfactor;
                    ptWs.Cells[r, col++].Value = patient.phone;
                    ptWs.Cells[r, col++].Value = patient.address;
                    ptWs.Cells[r, col++].Value = patient.PreArtInStr;
                    ptWs.Cells[r, col++].Value = patient.ArtInStr;
                    ptWs.Cells[r, col++].Value = string.Empty;
                    ptWs.Cells[r, col++].Value = string.Empty;
                    if (patient.HivTestDt.HasValue && patient.HivTestDt != null)
                        ptWs.Cells[r, col++].Value = patient.HivTestDt.Value.ToString(DATE_FORMAT);
                    else ptWs.Cells[r, col++].Value = "";
                    if (patient.ArtInitDt.HasValue && patient.ArtInitDt != null)
                        ptWs.Cells[r, col++].Value = patient.ArtInitDt.Value.ToString(DATE_FORMAT);
                    else ptWs.Cells[r, col++].Value = patient.initialRegimen;
                }
                #endregion

                #region Art
                for (int i = 0; i < exportData.ArtStatusList.Count; i++)
                {
                    var art = exportData.ArtStatusList[i];
                    var r = i + 2;
                    var col = 1;
                    artWs.Cells[r, col++].Value = art.psiPatientId;
                    if (art.statusDate != null)
                        artWs.Cells[r, col++].Value = art.statusDate.ToString(DATE_FORMAT);
                    else artWs.Cells[r, col++].Value = string.Empty;
                    artWs.Cells[r, col++].Value = art.status;
                    artWs.Cells[r, col++].Value = art.statusDetail;
                    artWs.Cells[r, col++].Value = art.note;
                }
                #endregion

                #region Lab
                for (int i = 0; i < exportData.LabList.Count; i++)
                {
                    var lab = exportData.LabList[i];
                    var r = i + 2;
                    var col = 1;
                    labWs.Cells[r, col++].Value = lab.psiPatientId;
                    if (lab.labDate.HasValue && lab.labDate != null)
                        labWs.Cells[r, col++].Value = lab.labDate.Value.ToString(DATE_FORMAT);
                    else labWs.Cells[r, col++].Value = string.Empty;
                    labWs.Cells[r, col++].Value = lab.lab;
                    labWs.Cells[r, col++].Value = lab.result;
                    labWs.Cells[r, col++].Value = lab.vlReason;
                    labWs.Cells[r, col++].Value = lab.specimenType;
                    labWs.Cells[r, col++].Value = string.Empty;
                    if (lab.specimenDate.HasValue && lab.specimenDate != null)
                        labWs.Cells[r, col++].Value = lab.specimenDate.Value.ToString(DATE_FORMAT);
                }
                #endregion

                #region OI  
                for (int i = 0; i < exportData.OIList.Count; i++)
                {
                    var oi = exportData.OIList[i];
                    var r = i + 2;
                    var col = 1;
                    oiWs.Cells[r, col++].Value = oi.psiPatientId;
                    if (oi.oiDate != null)
                        oiWs.Cells[r, col++].Value = oi.oiDate.ToString(DATE_FORMAT);
                    else oiWs.Cells[r, col++].Value = string.Empty;
                    oiWs.Cells[r, col++].Value = oi.oi;   
                }
                #endregion

                #region TB  
                for (int i = 0; i < exportData.TBList.Count; i++)
                {
                    var tb = exportData.TBList[i];
                    var r = i + 2;
                    var col = 1;
                    tbWs.Cells[r, col++].Value = tb.psiPatientId;
                    if (tb.tbStartDate != null)
                        tbWs.Cells[r, col++].Value = tb.tbStartDate.ToString(DATE_FORMAT);
                    else tbWs.Cells[r, col++].Value = string.Empty;
                    tbWs.Cells[r, col++].Value = tb.tbCode;
                    tbWs.Cells[r, col++].Value = tb.tbDescription;
                    if (tb.tbOutcomeDt.HasValue && tb.tbOutcomeDt.Value != null)
                        tbWs.Cells[r, col++].Value = tb.tbOutcomeDt.Value.ToString(DATE_FORMAT);
                    else tbWs.Cells[r, col++].Value = string.Empty;
                    tbWs.Cells[r, col++].Value = tb.tbOUtcomeStatus;
                }
                #endregion

                #region Visits  
                for (int i = 0; i < exportData.VisitList.Count; i++)
                {
                    var vt = exportData.VisitList[i];
                    var r = i + 2;
                    var col = 1;
                    vtWs.Cells[r, col++].Value = vt.psiPatientId;
                    if (vt.lastVisitDate != null)
                        vtWs.Cells[r, col++].Value = vt.lastVisitDate.ToString(DATE_FORMAT);
                    else vtWs.Cells[r, col++].Value = string.Empty;
                    if (vt.nextVisitDate.HasValue && vt.nextVisitDate.Value != null)
                        vtWs.Cells[r, col++].Value = vt.nextVisitDate.Value.ToString(DATE_FORMAT);
                    else vtWs.Cells[r, col++].Value = string.Empty;
                    vtWs.Cells[r, col++].Value = vt.weight;
                    vtWs.Cells[r, col++].Value = vt.oiStr;
                    vtWs.Cells[r, col++].Value = vt.cptStr;
                    vtWs.Cells[r, col++].Value = vt.tbStatus;
                    if (vt.tbDiagnosisDt.HasValue && vt.tbDiagnosisDt.Value != null)
                        vtWs.Cells[r, col++].Value = vt.tbDiagnosisDt.Value.ToString(DATE_FORMAT);
                    else vtWs.Cells[r, col++].Value = string.Empty;
                    vtWs.Cells[r, col++].Value = vt.tptFirstVisitYr;
                    vtWs.Cells[r, col++].Value = vt.tptEvalution;
                    vtWs.Cells[r, col++].Value = vt.tptDecision;
                    vtWs.Cells[r, col++].Value = vt.tptReason;
                    vtWs.Cells[r, col++].Value = vt.tptOutcome;
                    vtWs.Cells[r, col++].Value = vt.adherence;
                    vtWs.Cells[r, col++].Value = string.Empty;
                    vtWs.Cells[r, col++].Value = vt.note;
                    vtWs.Cells[r, col++].Value = vt.who;
                }
                #endregion

                //Instead of converting to bytes, you could also use FileInfo
                FileInfo newFi = new FileInfo(outputFileName);
                p.SaveAs(newFi);



            }
            return true;
        }
    }
}
