using OfficeOpenXml;
using OpenMRSLite.DAL;
using OpenMRSLite.Dialogs;
using OpenMRSLite.Models.Local;
using Syncfusion.Data.Extensions;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenMRSLite.Helpers.PSI
{

    public static class ImportPsiData
    {

        public static void Import(ImportDialog dialog, string fileName, string siteName)
        {
            FileInfo fi = new FileInfo(fileName);
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            GlobalVars.loadRevDicts();

            using (var p = new ExcelPackage(fi))
            {
                ExcelWorksheet pws = p.Workbook.Worksheets[0];
                //Console.WriteLine($"Patients Rows: {pws.Dimension.End.Row} | Cols: {pws.Dimension.End.Column}");
                List<PsiPatientModel> pts = PsiPatientModel.ToList(pws);
                
                ExcelWorksheet artWs = p.Workbook.Worksheets[1];
                //Console.WriteLine($"Art Status Rows: {artWs.Dimension.End.Row} | Cols: {artWs.Dimension.End.Column}");
                List<PsiArtStatusModel> arts = PsiArtStatusModel.ToList(artWs);
                
                ExcelWorksheet clientWs = p.Workbook.Worksheets[5];
                //Console.WriteLine($"Client Status Rows: {clientWs.Dimension.End.Row} | Cols: {clientWs.Dimension.End.Column}");
                List<PsiClientStatusModel> clientStatus = PsiClientStatusModel.ToList(clientWs);

                ExcelWorksheet labWs = p.Workbook.Worksheets[3];
                //Console.WriteLine($"Lab Rows: {labWs.Dimension.End.Row} | Cols: {labWs.Dimension.End.Column}");
                List<PsiLabModel> labs = PsiLabModel.ToList(labWs);

                ExcelWorksheet visitWs = p.Workbook.Worksheets[2];
                //Console.WriteLine($"Visits Rows: {visitWs.Dimension.End.Row} | Cols: {visitWs.Dimension.End.Column}");
                List<PsiVisitModel> visits = PsiVisitModel.ToList(visitWs);

                ExcelWorksheet oiWs = p.Workbook.Worksheets[6];
                //Console.WriteLine($"OI Rows: {oiWs.Dimension.End.Row} | Cols: {oiWs.Dimension.End.Column}");
                List<PsiOIModel> oiList = PsiOIModel.ToList(oiWs);

                ExcelWorksheet tbWs = p.Workbook.Worksheets[4];
                Console.WriteLine($"TB Rows: {tbWs.Dimension.End.Row} | Cols: {tbWs.Dimension.End.Column}");
                List<PsiTBModel> tbList = PsiTBModel.ToList(tbWs);

                int count = 0;
                dialog.Dispatcher.Invoke(new Action(delegate ()
                {
                    dialog.pbar.Maximum = pts.Count;
                }));

                List<Models.Local.PatientModel> patientList = new List<Models.Local.PatientModel>();
                foreach (var pt in pts)
                {
                    var localPt = new Models.Local.PatientModel(pt);
                    localPt.Visits = new List<Models.Local.VisitModel>();
                    localPt.Outcomes = new List<OutcomeModel>();
                    localPt.ARTHistories = new List<ArtHistoryModel>();

                    var psiVisits = visits.Where(x => x.psiPatientId == pt.psiPatientId).OrderBy(x => x.lastVisitDate).ToList();
                    
                    var firstVisit = psiVisits.FirstOrDefault();
                    var VisitDtList = psiVisits.Select(x=> x.lastVisitDate.Date).ToList();
                    var psiArtStatus = arts.Where(x => x.psiPatientId == pt.psiPatientId).OrderBy(x => x.statusDate).ToList();
                    var psiClientStatus = clientStatus.Where(x => x.psiPatientId == pt.psiPatientId).OrderBy(x => x.statusDate).ToList();
                    var psiLab = labs.Where(x => x.psiPatientId == pt.psiPatientId).OrderBy(x => x.labDate).ToList();
                    var psiOI = oiList.Where(x => x.psiPatientId == pt.psiPatientId).OrderBy(x => x.oiDate).ToList();
                    
                    var psiTB = tbList.Where(x => x.psiPatientId == pt.psiPatientId).OrderBy(x => x.tbStartDate).ToList();

                    bool prevTB = false;
                    bool changeArt = false;
                    Models.Local.VisitModel prevVisit = null; // used for prev drug only

                    int artCount = -1;
                    foreach (var v in psiVisits)
                    {
                        var LocalVisit = new Models.Local.VisitModel(v);
                        Models.Local.VisitModel extraVisit = null;
                        int prevCount = artCount;

                        #region ART
                        for (int i= prevCount+1; i < psiArtStatus.Count; i++)
                        {
                            //Debug.WriteLine(psiArtStatus[i].statusDate);
                            int type = GlobalVars.PsiArtStatus[psiArtStatus[i].status];
                            // 2 , 3 , 4 art
                            // 9 outcome
                            if (type == ARTRegimenHelper.ART_Tx || type == ARTRegimenHelper.ART_SUB || type == ARTRegimenHelper.ART_SWITCH)
                            {
                                //for art history data
                                if (localPt.ArtBefore && psiArtStatus[i].statusDate.Date < firstVisit.lastVisitDate.Date)
                                {
                                    ArtHistoryModel artHty = new ArtHistoryModel();
                                    artHty.ArtStartDt = psiArtStatus[i].statusDate.Date;
                                    artHty.ArtLine = ARTRegimenHelper.PsiArtLineMap[psiArtStatus[i].status];
                                    artHty.ArtDrug = ARTRegimenHelper.PsiArtCommentMap[psiArtStatus[i].statusDetail];
                                    if (psiArtStatus[i].statusDetail.Contains("TDF/3TC/EFV"))
                                    {
                                        if (psiArtStatus[i].statusDetail.Contains("400"))
                                            artHty.ArtDosage = "300/300/400";
                                    }
                                    else artHty.ArtDosage = ARTRegimenHelper.ArtDosageDict[artHty.ArtDrug];

                                    if (psiArtStatus.Count - 1 == i) artHty.ArtEndDt = v.lastVisitDate.Date;
                                    else artHty.ArtEndDt = psiArtStatus[i + 1].statusDate.Date;

                                    if (localPt.ArtStartDt == null)
                                        localPt.ArtStartDt = psiArtStatus[i].statusDate.Date;
                                    else changeArt = true;

                                    localPt.LastChangedArtDt = psiArtStatus[i].statusDate.Date;
                                    localPt.ARTHistories.Add(artHty);
                                    artCount = i;
                                }
                                else
                                {
                                    //if (psiArtStatus[i].note != null && psiArtStatus[i].note != "" && psiArtStatus[i].note.Equals("Restart"))
                                    if ((!string.IsNullOrEmpty(psiArtStatus[i].status) && psiArtStatus[i].status.ToLower().Contains("restart"))
                                        || (!string.IsNullOrEmpty(psiArtStatus[i].note) && psiArtStatus[i].note.ToLower().Contains("restart")))
                                    {
                                        type = ARTRegimenHelper.ART_RESTART;
                                    }

                                    if (psiArtStatus[i].statusDate.Date == LocalVisit.VisitDt.Date)
                                    {
                                        if (localPt.ArtStartDt == null)
                                            localPt.ArtStartDt = psiArtStatus[i].statusDate.Date;
                                        else changeArt = true;

                                        localPt.LastChangedArtDt = psiArtStatus[i].statusDate.Date;

                                        LocalVisit.GetArt(psiArtStatus[i]); //changeArt
                                        LocalVisit.ArtChangeType = type;
                                        if (localPt.ArtStartDt.HasValue && localPt.ArtStartDt.Value.Date == LocalVisit.VisitDt.Date)
                                        {
                                            localPt.ArtStartRegimen = LocalVisit.ArtDrugCombined;
                                        }
                                        localPt.CurrentArtRegimen = LocalVisit.ArtDrugCombined;
                                        localPt.CurrentArtLine = LocalVisit.ArtLine;
                                        if (changeArt)
                                        {
                                            LocalVisit.ArtReason = 1;
                                            changeArt = false;
                                        }
                                        prevVisit = (Models.Local.VisitModel)LocalVisit.Clone();
                                        artCount = i;
                                    }
                                    else if (//psiArtStatus[i].statusDate.Date != LocalVisit.VisitDt.Date && 
                                        psiArtStatus[i].statusDate.Date < LocalVisit.VisitDt.Date
                                        && !VisitDtList.Contains(psiArtStatus[i].statusDate.Date))
                                    {
                                        VisitDtList.Add(psiArtStatus[i].statusDate);
                                        LocalVisit.GetArt(psiArtStatus[i]);
                                        extraVisit = (Models.Local.VisitModel) LocalVisit.Clone();
                                        extraVisit.VisitDt = psiArtStatus[i].statusDate.Date;
                                        extraVisit.NextVisitDt = LocalVisit.VisitDt;
                                        //extraVisit.GetArt(psiArtStatus[i]);
                                        extraVisit.ArtChangeType = type;

                                        if (changeArt) LocalVisit.ArtReason = 1;
                                        if (!localPt.ArtStartDt.HasValue)
                                        {
                                            localPt.ArtStartDt = psiArtStatus[i].statusDate;
                                            localPt.ArtStartRegimen = extraVisit.ArtDrugCombined;
                                        }
                                        localPt.CurrentArtRegimen = extraVisit.ArtDrugCombined;
                                        localPt.CurrentArtLine = extraVisit.ArtLine;
                                        LocalVisit.ArtChangeType = GlobalVars.ART_Tx;
                                        localPt.Visits.Add(extraVisit);
                                        prevVisit = (Models.Local.VisitModel) extraVisit.Clone();
                                        artCount = i;
                                    }
                                    else if (psiArtStatus[i].statusDate.Date > LocalVisit.VisitDt.Date)
                                    {
                                        break;
                                    }
                                }
                            }
                            else if (type == ARTRegimenHelper.PATIENT_OUTCOMES)
                            {
                                artCount = i;
                                if (GlobalVars.PsiPatientOutcomes[psiArtStatus[i].statusDetail] == ARTRegimenHelper.ART_STOP)
                                {
                                    LocalVisit.ArtChangeType = ARTRegimenHelper.ART_STOP;
                                    LocalVisit.ArtReason = 1;
                                    localPt.CurrentArtRegimen = string.Empty;
                                    localPt.CurrentArtLine = 0;
                                    prevVisit = null;
                                }
                                else
                                {
                                    if (psiArtStatus[i].statusDate.Date >= LocalVisit.VisitDt.Date)
                                    {
                                        var localOutcome = new OutcomeModel(psiArtStatus[i]);
                                        if (localOutcome.OutcomeType > 0)
                                        {
                                            // need to check where visit is added or not for outcome
                                            //prevOutcomeDate = localOutcome.OutcomeDt;
                                            localPt.Outcomes.Add(localOutcome);
                                        }
                                    }
                                }
                            }
                            else
                            {
                                artCount = i;
                                continue;
                            }
                        }
                        #endregion

                        List<string> newOiList = new List<string>();
                        bool IsOther = false;
                        if (v.oi.HasValue && v.oi.Value)
                            foreach (var oi in psiOI)
                            {
                                if (v.lastVisitDate.Date == oi.oiDate.Date)
                                {
                                    if (GlobalVars.RevOiDcit.ContainsKey(oi.oi))
                                        newOiList.Add(GlobalVars.RevOiDcit[oi.oi]);
                                    else
                                        IsOther = true;
                                }
                            }

                        if (IsOther) newOiList.Add("Other");
                        LocalVisit.OI = String.Join("|", newOiList);

                        #region TB
                        foreach (var tb in psiTB)
                        {
                            if (v.lastVisitDate.Date >= tb.tbStartDate.Date && LocalVisit.TBStatus == GlobalVars.TB_TB
                                && (!tb.tbOutcomeDt.HasValue || (tb.tbOutcomeDt.HasValue && v.lastVisitDate.Date < tb.tbOutcomeDt.Value.Date)))
                            {
                                prevTB = true;
                                LocalVisit.TbStartDt = tb.tbStartDate.Date;
                                LocalVisit.TbNumber = tb.tbCode;
                                if(GlobalVars.PsiTBRegimen.ContainsKey(tb.tbDescription))
                                    LocalVisit.TbRegimen = GlobalVars.PsiTBRegimen[tb.tbDescription];
                                break;
                            }
                            else if (prevTB && (tb.tbOutcomeDt.HasValue && v.lastVisitDate.Date >= tb.tbOutcomeDt.Value.Date))
                            {
                                prevTB = false;
                                LocalVisit.TbStartDt = tb.tbStartDate.Date;
                                LocalVisit.TbNumber = tb.tbCode;
                                if (GlobalVars.PsiTBRegimen.ContainsKey(tb.tbDescription))
                                    LocalVisit.TbRegimen = GlobalVars.PsiTBRegimen[tb.tbDescription];
                                if (GlobalVars.PsiTbOutcomeDict.ContainsKey(tb.tbOUtcomeStatus))
                                    LocalVisit.TbOutcome = GlobalVars.PsiTbOutcomeDict[tb.tbOUtcomeStatus];
                                else LocalVisit.TbOutcome = 2;
                                LocalVisit.TbStopDt = tb.tbOutcomeDt;
                                break;
                            }
                        }
                        #endregion

                        #region IPT
                        LocalVisit.IPTDecision = v.tptDecision;
                        if (v.tptDecision != null && v.tptDecision.HasValue) LocalVisit.IPT = v.tptDecision.Value;

                        // ipt start date field is not contained in psi excel
                        if (LocalVisit.IPTDecision == true) LocalVisit.IPTStartDt = LocalVisit.VisitDt;
                        else if (LocalVisit.IPTDecision == false)
                        {
                            if (v.tptReason != null && v.tptReason != "")
                            {
                                if (v.tptReason.Equals(GlobalVars.PSI_TPT_REASON_PT_DECISION, StringComparison.OrdinalIgnoreCase))
                                    LocalVisit.IPTReason = 1;
                                else if (v.tptReason.Equals(GlobalVars.PSI_TPT_REASON_PT_COUNSELLING, StringComparison.OrdinalIgnoreCase))
                                    LocalVisit.IPTReason = 2;
                                if (v.tptReason.Equals(GlobalVars.PSI_TPT_REASON_OTHER, StringComparison.OrdinalIgnoreCase))
                                    LocalVisit.IPTReason = 5;
                            }
                            /*
                            if (v.IPTOutcome == 2) vt.tptOutcome = "Complete TX >= 6 Months";
                            else if (v.IPTOutcome == 3) vt.tptOutcome = "Incomplete TX";
                            else if (v.IPTOutcome == 6) vt.tptOutcome = "Transfer out during TPT";
                            */
                        }
                        #endregion

                        #region ViralLoad
                        var VlList = psiLab.Where(x => x.lab == GlobalVars.PSI_VL).OrderBy(x => x.labDate).ToList();
                        foreach (var lab in VlList)
                        {
                            if ((lab.specimenDate.HasValue && v.lastVisitDate.Date == lab.specimenDate.Value.Date)
                                || v.lastVisitDate.Date == lab.labDate.Value.Date)
                            {
                                if (lab.result != null && lab.result != "")
                                {
                                    if (lab.result.Equals("Not Detected", StringComparison.OrdinalIgnoreCase)) LocalVisit.VL = GlobalVars.UNDETECTED;
                                    else if (lab.result.IndexOf("TND", StringComparison.OrdinalIgnoreCase) > -1) LocalVisit.VL = GlobalVars.UNDETECTED;
                                    else if (lab.result.Contains("<20")) LocalVisit.VL = 20;
                                    else if (lab.result.Contains("<40")) LocalVisit.VL = 40;
                                    else if (lab.result.Contains("<1000")) LocalVisit.VL = 999;
                                    else if (lab.result.Contains(">1000") || lab.result.Contains(">=1000")) LocalVisit.VL = 1000;
                                    else
                                    {
                                        var dbVal = double.Parse(lab.result);
                                        LocalVisit.VL = (int?)dbVal;
                                    }
                                    LocalVisit.VLResultDt = lab.labDate;
                                }
                                if (lab.vlReason != null && lab.vlReason != "") LocalVisit.VLReason = GlobalVars.PsiVLReason[lab.vlReason];
                                if (lab.specimenType != null && lab.specimenType != "") LocalVisit.Specimentype = GlobalVars.PsiSpecimenType[lab.specimenType];

                                if (lab.specimenDate != null && lab.specimenDate.HasValue)
                                {
                                    LocalVisit.VLSampleCollectDt = lab.specimenDate;
                                }
                                else
                                {
                                    var prevMth = v.lastVisitDate.AddMonths(-1);
                                    var specList = psiLab.Where(x => x.lab == GlobalVars.PSI_VL_SPECIMEN 
                                        && x.labDate.Value.Date <= v.lastVisitDate.Date && x.labDate.Value.Year == v.lastVisitDate.Year
                                        && (x.labDate.Value.Month == prevMth.Month || x.labDate.Value.Month == v.lastVisitDate.Month)).OrderByDescending(x => x.labDate).FirstOrDefault();
                                    
                                    if(specList != null)
                                    {
                                        LocalVisit.VLSampleCollectDt = specList.labDate;
                                        if (string.IsNullOrEmpty(lab.vlReason) && !string.IsNullOrEmpty(specList.vlReason))
                                        {
                                            LocalVisit.VLReason = GlobalVars.PsiVLReason[specList.vlReason];
                                        }
                                        if (string.IsNullOrEmpty(lab.specimenType) && !string.IsNullOrEmpty(specList.specimenType))
                                        {
                                            LocalVisit.Specimentype = GlobalVars.PsiSpecimenType[specList.specimenType];
                                        }
                                    }
                                    
                                }
                                break;
                            }
                            else if (v.lastVisitDate.Date < lab.labDate.Value.Date)
                            {
                                var lastVisit = psiVisits.Where(x=> x.lastVisitDate.Date < lab.labDate.Value.Date).OrderByDescending(x=>x.lastVisitDate.Date).First();
                                if(lastVisit.lastVisitDate == v.lastVisitDate.Date)
                                {
                                    if (lab.result != null && lab.result != "")
                                    {
                                        if (lab.result.Equals("Not Detected", StringComparison.OrdinalIgnoreCase)) LocalVisit.VL = GlobalVars.UNDETECTED;
                                        else if (lab.result.IndexOf("TND", StringComparison.OrdinalIgnoreCase) > -1) LocalVisit.VL = GlobalVars.UNDETECTED;
                                        else if (lab.result.Contains("<20")) LocalVisit.VL = 20;
                                        else if (lab.result.Contains("<40")) LocalVisit.VL = 40;
                                        else if (lab.result.Contains("<1000")) LocalVisit.VL = 999;
                                        else if (lab.result.Contains(">1000") || lab.result.Contains(">=1000")) LocalVisit.VL = 1000;
                                        else
                                        {
                                            var dbVal = double.Parse(lab.result);
                                            LocalVisit.VL = (int?)dbVal;
                                        }
                                        LocalVisit.VLResultDt = lab.labDate;
                                    }

                                    if (lab.vlReason != null && lab.vlReason != "") LocalVisit.VLReason = GlobalVars.PsiVLReason[lab.vlReason];
                                    if (lab.specimenType != null && lab.specimenType != "") LocalVisit.Specimentype = GlobalVars.PsiSpecimenType[lab.specimenType];

                                    if (lab.specimenDate != null && lab.specimenDate.HasValue)
                                    {
                                        LocalVisit.VLSampleCollectDt = lab.specimenDate;
                                    }
                                    else
                                    {
                                        var prevMth = v.lastVisitDate.AddMonths(-1);
                                        var specList = psiLab.Where(x => x.lab == GlobalVars.PSI_VL_SPECIMEN
                                            && x.labDate.Value.Date <= v.lastVisitDate.Date && x.labDate.Value.Year == v.lastVisitDate.Year
                                            && (x.labDate.Value.Month == prevMth.Month || x.labDate.Value.Month == v.lastVisitDate.Month)).OrderByDescending(x => x.labDate).FirstOrDefault();

                                        if (specList != null)
                                        {
                                            LocalVisit.VLSampleCollectDt = specList.labDate;
                                            if (string.IsNullOrEmpty(lab.vlReason) && !string.IsNullOrEmpty(specList.vlReason))
                                            {
                                                LocalVisit.VLReason = GlobalVars.PsiVLReason[specList.vlReason];
                                            }
                                            if (string.IsNullOrEmpty(lab.specimenType) && !string.IsNullOrEmpty(specList.specimenType))
                                            {
                                                LocalVisit.Specimentype = GlobalVars.PsiSpecimenType[specList.specimenType];
                                            }
                                        }

                                    }                                    
                                    break;
                                }
                            }
                        }
                        #endregion

                        #region CD4
                        var Cd4List = psiLab.Where(x => x.lab == GlobalVars.PSI_CD4).OrderBy(x => x.labDate).ToList();
                        foreach (var lab in Cd4List)
                        {
                            if (string.IsNullOrEmpty(lab.result))
                            {
                                continue;
                            }

                            if (v.lastVisitDate.Date == lab.labDate)
                            {
                                var dbVal = double.Parse(lab.result);
                                LocalVisit.CD4 = (int?)dbVal;
                                LocalVisit.CD4ResultDt = lab.labDate;
                                break;
                            }
                            else if (v.lastVisitDate.Date <= lab.labDate)
                            {
                                var lastVisit = psiVisits.Where(x => x.lastVisitDate.Date <= lab.labDate.Value.Date).OrderByDescending(x => x.lastVisitDate.Date).First();
                                if (lastVisit.lastVisitDate == v.lastVisitDate.Date)
                                {
                                    var dbVal = double.Parse(lab.result);
                                    LocalVisit.CD4 = (int?)dbVal;
                                    LocalVisit.CD4ResultDt = lab.labDate;
                                    break;
                                }                                    
                            }
                        }
                        #endregion

                        #region Cr
                        var CrList = psiLab.Where(x => x.lab == GlobalVars.PSI_CR).OrderBy(x => x.labDate).ToList();
                        foreach (var lab in CrList)
                        {
                            if (v.lastVisitDate.Date == lab.labDate)
                            {
                                if(lab.result != "")
                                {
                                    LocalVisit.Cr = Decimal.Parse(lab.result);
                                    break;
                                }                                
                            }
                            else if (v.lastVisitDate.Date <= lab.labDate)
                            {
                                var lastVisit = psiVisits.Where(x => x.lastVisitDate.Date <= lab.labDate.Value.Date).OrderByDescending(x => x.lastVisitDate.Date).First();
                                if (lastVisit.lastVisitDate == v.lastVisitDate.Date)
                                {
                                    LocalVisit.Cr = Decimal.Parse(lab.result);
                                    break;
                                }
                            }
                        }
                        #endregion

                        #region HBV Non-R
                        var HBVNRList = psiLab.Where(x => x.lab == GlobalVars.PSI_HBV_NR).OrderBy(x => x.labDate).ToList();
                        foreach (var lab in HBVNRList)
                        {
                            if (v.lastVisitDate.Date == lab.labDate)
                            {
                                LocalVisit.HBV = false;
                                LocalVisit.HBVResultDt = lab.labDate;
                                break;
                            }
                            else if (v.lastVisitDate.Date <= lab.labDate)
                            {
                                var lastVisit = psiVisits.Where(x => x.lastVisitDate.Date <= lab.labDate.Value.Date).OrderByDescending(x => x.lastVisitDate.Date).First();
                                if (lastVisit.lastVisitDate == v.lastVisitDate.Date)
                                {
                                    LocalVisit.HBV = false;
                                    LocalVisit.HBVResultDt = lab.labDate;
                                    break;
                                }
                            }
                        }
                        #endregion

                        #region HBV-R
                        var HBVRList = psiLab.Where(x => x.lab == GlobalVars.PSI_HBV_R).OrderBy(x => x.labDate).ToList();
                        foreach (var lab in HBVRList)
                        {
                            if (v.lastVisitDate.Date == lab.labDate)
                            {
                                LocalVisit.HBV = true;
                                LocalVisit.HBVResultDt = lab.labDate;
                                break;
                            }
                            else if (v.lastVisitDate.Date <= lab.labDate)
                            {
                                var lastVisit = psiVisits.Where(x => x.lastVisitDate.Date <= lab.labDate.Value.Date).OrderByDescending(x => x.lastVisitDate.Date).First();
                                if (lastVisit.lastVisitDate == v.lastVisitDate.Date)
                                {
                                    LocalVisit.HBV = true;
                                    LocalVisit.HBVResultDt = lab.labDate;
                                    break;
                                }
                            }
                        }
                        #endregion

                        #region HCV Non-R
                        var HCVNRList = psiLab.Where(x => x.lab == GlobalVars.PSI_HCV_NR).OrderBy(x => x.labDate).ToList();
                        foreach (var lab in HCVNRList)
                        {
                            if (v.lastVisitDate.Date == lab.labDate)
                            {
                                LocalVisit.HCV = false;
                                LocalVisit.HCVResultDt = lab.labDate;
                                break;
                            }
                            else if (v.lastVisitDate.Date <= lab.labDate)
                            {
                                var lastVisit = psiVisits.Where(x => x.lastVisitDate.Date <= lab.labDate.Value.Date).OrderByDescending(x => x.lastVisitDate.Date).First();
                                if (lastVisit.lastVisitDate == v.lastVisitDate.Date)
                                {
                                    LocalVisit.HCV = false;
                                    LocalVisit.HCVResultDt = lab.labDate;
                                    break;
                                }
                            }
                        }
                        #endregion

                        #region HCV-R
                        var HCVRList = psiLab.Where(x => x.lab == GlobalVars.PSI_HCV_R).OrderBy(x => x.labDate).ToList();
                        foreach (var lab in HCVRList)
                        {
                            if (v.lastVisitDate.Date == lab.labDate)
                            {
                                LocalVisit.HCV = true;
                                LocalVisit.HCVResultDt = lab.labDate;
                                break;
                            }
                            else if (v.lastVisitDate.Date <= lab.labDate)
                            {
                                var lastVisit = psiVisits.Where(x => x.lastVisitDate.Date <= lab.labDate.Value.Date).OrderByDescending(x => x.lastVisitDate.Date).First();
                                if (lastVisit.lastVisitDate == v.lastVisitDate.Date)
                                {
                                    LocalVisit.HCV = true;
                                    LocalVisit.HCVResultDt = lab.labDate;
                                    break;
                                }
                            }
                        }
                        #endregion

                        #region HB
                        var HBList = psiLab.Where(x => x.lab == GlobalVars.PSI_HB && !string.IsNullOrEmpty(x.result)).OrderBy(x => x.labDate).ToList();
                        foreach (var lab in HBList)
                        {
                            try
                            {
                                if (v.lastVisitDate.Date == lab.labDate)
                                {
                                    LocalVisit.Hb = Decimal.Parse(lab.result);
                                    LocalVisit.HBVResultDt = lab.labDate;
                                    break;
                                }
                                else if (v.lastVisitDate.Date <= lab.labDate)
                                {
                                    var lastVisit = psiVisits.Where(x => x.lastVisitDate.Date <= lab.labDate.Value.Date).OrderByDescending(x => x.lastVisitDate.Date).First();
                                    if (lastVisit.lastVisitDate == v.lastVisitDate.Date)
                                    {
                                        LocalVisit.Hb = Decimal.Parse(lab.result);
                                        LocalVisit.HBVResultDt = lab.labDate;
                                        break;
                                    }
                                }
                            }
                            catch
                            {

                            }
                        }
                        #endregion

                        #region ALT
                        var ALTList = psiLab.Where(x => x.lab == GlobalVars.PSI_ALT && !string.IsNullOrEmpty(x.result)).OrderBy(x => x.labDate).ToList();
                        foreach (var lab in ALTList)
                        {
                            try
                            {
                                if (v.lastVisitDate.Date == lab.labDate)
                                {
                                    LocalVisit.ALT = Decimal.Parse(lab.result);
                                    break;
                                }
                                else if (v.lastVisitDate.Date <= lab.labDate)
                                {
                                    var lastVisit = psiVisits.Where(x => x.lastVisitDate.Date <= lab.labDate.Value.Date).OrderByDescending(x => x.lastVisitDate.Date).First();
                                    if (lastVisit.lastVisitDate == v.lastVisitDate.Date)
                                    {
                                        LocalVisit.ALT = Decimal.Parse(lab.result);
                                        break;
                                    }
                                }
                            }
                            catch
                            {

                            }
                        }
                        #endregion

                        if (!changeArt && prevVisit != null)
                        {
                            LocalVisit.ArtLine = prevVisit.ArtLine;
                            LocalVisit.ArtDrugCombined = prevVisit.ArtDrugCombined;
                            LocalVisit.ArtDosageCombined = prevVisit.ArtDosageCombined;
                            LocalVisit.ArtDrugName1 = prevVisit.ArtDrugName1;
                            LocalVisit.ArtDrugDose1 = prevVisit.ArtDrugDose1;
                            LocalVisit.ArtDrugName2 = prevVisit.ArtDrugName2;
                            LocalVisit.ArtDrugDose2 = prevVisit.ArtDrugDose2;
                            LocalVisit.ArtDrugName3 = prevVisit.ArtDrugName3;
                            LocalVisit.ArtDrugDose3 = prevVisit.ArtDrugDose3;
                            LocalVisit.ArtDrugName4 = prevVisit.ArtDrugName4;
                            LocalVisit.ArtDrugDose4 = prevVisit.ArtDrugDose4;
                            LocalVisit.ArtChangeType = prevVisit.ArtChangeType;
                        }
                        localPt.Visits.Add(LocalVisit);
                    }

                    
                    patientList.Add(localPt);
                    count++;
                    dialog.Dispatcher.Invoke(new Action(delegate ()
                    {
                        dialog.pbar.Value = count;
                    }));
                }

                var db = LocalDb.Instance.db;
                db.RunInTransaction(() =>
                {
                    foreach (var pt in patientList)
                    {
                        db.InsertOrReplace(pt);
                        foreach (var v in pt.Visits)
                        {
                            v.PatientId = pt.PatientId.Value;
                            db.InsertOrReplace(v);
                        }

                        foreach (var rec in pt.Outcomes)
                        {
                            rec.PatientId = pt.PatientId.Value;
                            db.InsertOrReplace(rec);
                        }
                    }
                });
            }
        }

    }
}
