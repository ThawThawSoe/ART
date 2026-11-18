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

namespace OpenMRSLite.Helpers.Import
{
    public class LegacyExcelImporter
    {
        string fileName;
        public LegacyExcelImporter(string fileName) => this.fileName = fileName;

        public void startImport()
        {
            FileInfo fi = new FileInfo(fileName);
            List<PatientModel> ptList = new List<PatientModel>();
            var db = LocalDb.Instance.db;

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using (var pack = new ExcelPackage(fi))
            {
                var bl = pack.Workbook.Worksheets[0];
                var vw = pack.Workbook.Worksheets[1];
                List<VisitModel> allVisits = new List<VisitModel>();
                List<PatientModel> allPatients = new List<PatientModel>();

                // Patients
                for (int r = 2; r <= bl.Dimension.End.Row; r++)
                {
                    var patient = new PatientModel();
                    patient.Name = bl.Cells[r, 2].Value.ToString();

                    int bdt = 0;
                    if (int.TryParse(bl.Cells[r, 3].Value.ToString(), out bdt))
                        patient.DOB = DateTime.FromOADate(bdt);
                    else
                        patient.DOB = DateTime.Parse(bl.Cells[r, 3].Value.ToString());

                    patient.Gender = bl.Cells[r, 4].Value.ToString().ToUpper() == "M" ? 1 : 2;

                    patient.ArtId = bl.Cells[r, 6].Value.ToString();
                    if (bl.Cells[r, 7].Value != null)
                    {
                        patient.IngoId = bl.Cells[r, 7].Value.ToString();
                        if (bl.Cells[r, 8].Value != null)
                            patient.IngoName = bl.Cells[r, 8].Value.ToString();
                        else
                            patient.IngoName = "162862";    // MSF 
                    }

                    if (bl.Cells[r, 9].Value != null)
                        patient.PatientPhoneNo = (bl.Cells[r, 9].Value.ToString()).Replace("-", "").Trim();
                    if (bl.Cells[r, 10].Value != null)
                        patient.Address = bl.Cells[r, 10].Value.ToString();
                    if (bl.Cells[r, 11].Value != null)
                    {
                        patient.Township = bl.Cells[r, 11].Value.ToString();
                        patient.Region = GlobalVars.RegionByTownship[patient.Township];
                    }
                    if (bl.Cells[r, 12].Value != null)
                        patient.SupporterName = bl.Cells[r, 12].Value.ToString();
                    if (bl.Cells[r, 13].Value != null)
                        patient.SupporterPhoneNo = (bl.Cells[r, 13].Value.ToString()).Replace("-", "").Trim();

                    if (bl.Cells[r, 14].Value != null && bl.Cells[r, 14].Value != "")
                    {
                        int dt = 0;
                        if (int.TryParse(bl.Cells[r, 14].Value.ToString(), out dt))
                            patient.HIVTestDt = DateTime.FromOADate(dt);
                        else
                            patient.HIVTestDt = DateTime.Parse(bl.Cells[r, 14].Value.ToString());

                        var testPlace = bl.Cells[r, 15].Value;
                        if (testPlace != null)
                            patient.HIVTestPlace = testPlace.ToString();
                        else
                            patient.HIVTestPlace = "Unknown Test Place";
                    }

                    if (bl.Cells[r, 16].Value != null)
                        patient.EntryPoint = int.Parse(bl.Cells[r, 16].Value.ToString());

                    if (bl.Cells[r, 18].Value != null)
                    {
                        var prevClinicName = bl.Cells[r, 17].Value;
                        if (prevClinicName != null)
                            patient.NameOfPrevClinic = prevClinicName.ToString();
                        else
                            patient.NameOfPrevClinic = "Unknown Clinic";
                        int dt = 0;
                        if (int.TryParse(bl.Cells[r, 18].Value.ToString(), out dt))
                            patient.TransferInDt = DateTime.FromOADate(dt);
                        else
                            patient.TransferInDt = DateTime.Parse(bl.Cells[r, 18].Value.ToString());
                    }

                    if (bl.Cells[r, 20].Value != null)
                        patient.Literate = bl.Cells[r, 20].Value.ToString().ToUpper() == "YES" ? true : false;

                    if (bl.Cells[r, 21].Value != null)
                        patient.MaritalStatus = int.Parse(bl.Cells[r, 21].Value.ToString());

                    if (bl.Cells[r, 22].Value != null)
                        patient.RiskFactor = int.Parse(bl.Cells[r, 22].Value.ToString());

                    if (bl.Cells[r, 23].Value != null)
                        patient.SubTherapy = bl.Cells[r, 23].Value.ToString().ToUpper() == "YES" ? true : false;

                    if (bl.Cells[r, 25].Value != null)
                        patient.ArtBefore = bl.Cells[r, 25].Value.ToString().ToUpper() == "YES" ? true : false;

                    if (bl.Cells[r, 30].Value != null)
                        patient.Employed = bl.Cells[r, 30].Value.ToString().ToUpper() == "YES" ? true : false;

                    if (bl.Cells[r, 31].Value != null)
                        patient.Alcoholism = int.Parse(bl.Cells[r, 31].Value.ToString());

                    #region ART Histories
                    
                    if (bl.Cells[r, 25].Value != null)
                    {
                        patient.ArtBefore = bl.Cells[r, 25].Value.ToString().Trim() == "Yes" ? true : false;
                        if (patient.ArtBefore)
                        {
                            // 1st
                            int artType = 2;
                            if (bl.Cells[r, 26].Value != null)
                                patient.ArtHistoryType = int.Parse(bl.Cells[r, 26].Value.ToString());
                            else
                                patient.ArtHistoryType = artType;
                            var col = 28;
                            if (bl.Cells[r, col].Value != null && bl.Cells[r, 32].Value != null)
                            {
                                var hist = new ArtHistoryModel();
                                hist.ArtDrug = bl.Cells[r, col].Value.ToString().Trim();
                                

                                if (bl.Cells[r, 27].Value != null)
                                    hist.ArtPlace = int.Parse(bl.Cells[r, 27].Value.ToString());
                                else
                                    hist.ArtPlace = 1;

                                //artType = hist.ARTType;
                                col = 32;
                                if (bl.Cells[r, col].Value != null)
                                {
                                    var artStartInt = 0;
                                    if (int.TryParse(bl.Cells[r, col].Value.ToString(), out artStartInt))
                                        hist.ArtStartDt = DateTime.FromOADate(artStartInt);
                                    else
                                        hist.ArtStartDt = DateTime.Parse(bl.Cells[r, col].Value.ToString());
                                }

                                col = 33;
                                if (bl.Cells[r, col].Value != null)
                                {
                                    var artStartInt = 0;
                                    if (int.TryParse(bl.Cells[r, col].Value.ToString(), out artStartInt))
                                        hist.ArtEndDt = DateTime.FromOADate(artStartInt);
                                    else
                                        hist.ArtEndDt = DateTime.Parse(bl.Cells[r, col].Value.ToString());
                                }
                                else if (bl.Cells[r, 29].Value != null)
                                {
                                    int months = int.Parse(bl.Cells[r, 29].Value.ToString());
                                    hist.ArtEndDt = hist.ArtStartDt.Value.AddMonths(months);
                                }
                                else
                                    hist.ArtEndDt = hist.ArtStartDt.Value.AddYears(1);

                                patient.ARTHistories.Add(hist);
                            }

                            // 2nd
                            col = 35;
                            if (bl.Cells[r, col].Value != null && bl.Cells[r, 37].Value != null)
                            {
                                var hist = new ArtHistoryModel();
                                hist.ArtDrug = bl.Cells[r, col].Value.ToString().Trim();
                                if (bl.Cells[r, 34].Value != null)
                                    hist.ArtPlace = int.Parse(bl.Cells[r, 34].Value.ToString());
                                else
                                    hist.ArtPlace = 1;
                                col = 37;
                                if (bl.Cells[r, col].Value != null)
                                {
                                    var artStartInt = 0;
                                    if (int.TryParse(bl.Cells[r, col].Value.ToString(), out artStartInt))
                                        hist.ArtStartDt = DateTime.FromOADate(artStartInt);
                                    else
                                        hist.ArtStartDt = DateTime.Parse(bl.Cells[r, col].Value.ToString());
                                }

                                col = 38;
                                if (bl.Cells[r, col].Value != null)
                                {
                                    var artStartInt = 0;
                                    if (int.TryParse(bl.Cells[r, col].Value.ToString(), out artStartInt))
                                        hist.ArtEndDt = DateTime.FromOADate(artStartInt);
                                    else
                                        hist.ArtEndDt = DateTime.Parse(bl.Cells[r, col].Value.ToString());
                                }
                                else if (bl.Cells[r, 36].Value != null)
                                {
                                    int months = int.Parse(bl.Cells[r, 36].Value.ToString());
                                    hist.ArtEndDt = hist.ArtStartDt.Value.AddMonths(months);
                                }
                                else
                                    hist.ArtEndDt = hist.ArtStartDt.Value.AddYears(1);

                                patient.ARTHistories.Add(hist);
                            }

                            // 3rd
                            col = 40;
                            if (bl.Cells[r, col].Value != null && bl.Cells[r, 42].Value != null)
                            {
                                var hist = new ArtHistoryModel();
                                hist.ArtDrug = bl.Cells[r, col].Value.ToString().Trim();
                                if (bl.Cells[r, 39].Value != null)
                                    hist.ArtPlace = int.Parse(bl.Cells[r, 39].Value.ToString());
                                else
                                    hist.ArtPlace = 1;

                                col = 42;
                                if (bl.Cells[r, col].Value != null)
                                {
                                    var artStartInt = 0;
                                    if (int.TryParse(bl.Cells[r, col].Value.ToString(), out artStartInt))
                                        hist.ArtStartDt = DateTime.FromOADate(artStartInt);
                                    else
                                        hist.ArtStartDt = DateTime.Parse(bl.Cells[r, col].Value.ToString());
                                }

                                col = 43;
                                if (bl.Cells[r, col].Value != null)
                                {
                                    var artStartInt = 0;
                                    if (int.TryParse(bl.Cells[r, col].Value.ToString(), out artStartInt))
                                        hist.ArtEndDt = DateTime.FromOADate(artStartInt);
                                    else
                                        hist.ArtEndDt = DateTime.Parse(bl.Cells[r, col].Value.ToString());
                                }
                                else if (bl.Cells[r, 41].Value != null)
                                {
                                    int months = int.Parse(bl.Cells[r, 41].Value.ToString());
                                    hist.ArtEndDt = hist.ArtStartDt.Value.AddMonths(months);
                                }
                                else
                                    hist.ArtEndDt = hist.ArtStartDt.Value.AddYears(1);

                                patient.ARTHistories.Add(hist);
                            }

                            // 4th
                            col = 45;
                            if (bl.Cells[r, col].Value != null && bl.Cells[r, 47].Value != null)
                            {
                                var hist = new ArtHistoryModel();
                                hist.ArtDrug = bl.Cells[r, col].Value.ToString().Trim();
                                if (bl.Cells[r, 44].Value != null)
                                    hist.ArtPlace = int.Parse(bl.Cells[r, 44].Value.ToString());
                                else
                                    hist.ArtPlace = 1;
                                col = 47;
                                if (bl.Cells[r, col].Value != null)
                                {
                                    var artStartInt = 0;
                                    if (int.TryParse(bl.Cells[r, col].Value.ToString(), out artStartInt))
                                        hist.ArtStartDt = DateTime.FromOADate(artStartInt);
                                    else
                                        hist.ArtStartDt = DateTime.Parse(bl.Cells[r, col].Value.ToString());
                                }

                                col = 48;
                                if (bl.Cells[r, col].Value != null)
                                {
                                    var artStartInt = 0;
                                    if (int.TryParse(bl.Cells[r, col].Value.ToString(), out artStartInt))
                                        hist.ArtEndDt = DateTime.FromOADate(artStartInt);
                                    else
                                        hist.ArtEndDt = DateTime.Parse(bl.Cells[r, col].Value.ToString());
                                }
                                else if (bl.Cells[r, 46].Value != null)
                                {
                                    int months = int.Parse(bl.Cells[r, 46].Value.ToString());
                                    hist.ArtEndDt = hist.ArtStartDt.Value.AddMonths(months);
                                }
                                else
                                    hist.ArtEndDt = hist.ArtStartDt.Value.AddYears(1);

                                patient.ARTHistories.Add(hist);
                            }
                            // 5th
                            col = 50;
                            if (bl.Cells[r, col].Value != null && bl.Cells[r, 52].Value != null)
                            {
                                var hist = new ArtHistoryModel();
                                hist.ArtDrug = bl.Cells[r, col].Value.ToString().Trim();
                                if (bl.Cells[r, 49].Value != null)
                                    hist.ArtPlace = int.Parse(bl.Cells[r, 49].Value.ToString());
                                else
                                    hist.ArtPlace = 1;
                                col = 52;
                                if (bl.Cells[r, col].Value != null)
                                {
                                    var artStartInt = 0;
                                    if (int.TryParse(bl.Cells[r, col].Value.ToString(), out artStartInt))
                                        hist.ArtStartDt = DateTime.FromOADate(artStartInt);
                                    else
                                        hist.ArtStartDt = DateTime.Parse(bl.Cells[r, col].Value.ToString());
                                }

                                col = 53;
                                if (bl.Cells[r, col].Value != null)
                                {
                                    var artStartInt = 0;
                                    if (int.TryParse(bl.Cells[r, col].Value.ToString(), out artStartInt))
                                        hist.ArtEndDt = DateTime.FromOADate(artStartInt);
                                    else
                                        hist.ArtEndDt = DateTime.Parse(bl.Cells[r, col].Value.ToString());
                                }
                                else if (bl.Cells[r, 51].Value != null)
                                {
                                    int months = int.Parse(bl.Cells[r, 51].Value.ToString());
                                    hist.ArtEndDt = hist.ArtStartDt.Value.AddMonths(months);
                                }
                                else
                                    hist.ArtEndDt = hist.ArtStartDt.Value.AddYears(1);

                                patient.ARTHistories.Add(hist);
                            }
                        }
                    }
                    
                    #endregion
                    allPatients.Add(patient);
                }

                db.InsertAll(allPatients);

                // Visits
                for (int r = 2; r <= vw.Dimension.End.Row; r++)
                {
                    var visit = new VisitModel();
                    visit.ArtDrugName5 = vw.Cells[r, 2].Value != null ? vw.Cells[r, 2].Value.ToString() : "";
                    if (vw.Cells[r, 7].Value != null)
                        visit.ArtDrugDispense5 = int.Parse(vw.Cells[r, 7].Value.ToString());

                    if (vw.Cells[r, 4].Value != null && vw.Cells[r, 4].Value.ToString().Length > 0)
                    {
                        int vdt = 0;
                        if (int.TryParse(vw.Cells[r, 4].Value.ToString(), out vdt))
                            visit.VisitDt = DateTime.FromOADate(vdt);
                        else
                            visit.VisitDt = DateTime.Parse(vw.Cells[r, 4].Value.ToString());

                        // Appointment Date
                        if (vw.Cells[r, 33].Value != null)
                        {
                            int dt = 0;
                            if (int.TryParse(vw.Cells[r, 33].Value.ToString(), out dt))
                                visit.NextVisitDt = DateTime.FromOADate(dt);
                            else
                                visit.NextVisitDt = DateTime.Parse(vw.Cells[r, 33].Value.ToString());
                        }
                        else
                            visit.NextVisitDt = visit.VisitDt.AddMonths(3);

                        if(vw.Cells[r, 34].Value != null && !string.IsNullOrEmpty(vw.Cells[r, 34].Value.ToString()))
                        {
                            if(vw.Cells[r, 34].Value.ToString().Contains("CTX"))
                                visit.CPT = true;
                        }
                        if (vw.Cells[r, 35].Value != null && !string.IsNullOrEmpty(vw.Cells[r, 35].Value.ToString()))
                        {
                                visit.OI = vw.Cells[r, 35].Value.ToString();
                        }


                        // ART Initiation Date
                        if (vw.Cells[r, 10].Value != null)
                        {
                            int artDt = 0;
                            if (int.TryParse(vw.Cells[r, 10].Value.ToString(), out artDt))
                                visit.TbStopDt = DateTime.FromOADate(artDt);
                        }
                        if (vw.Cells[r, 10].Value != null)
                        {
                            int artDt = 0;
                            if (int.TryParse(vw.Cells[r, 10].Value.ToString(), out artDt))
                                visit.TbStopDt = DateTime.FromOADate(artDt);
                        }


                        if (vw.Cells[r, 5].Value != null)
                        {
                            var vdrug = vw.Cells[r, 5].Value.ToString();
                            vdrug = ARTRegimenHelper.ArtConceptDict.FirstOrDefault(x => x.Key == vdrug).Key;
                            if (vdrug != null)
                            {
                                visit.ArtDrugCombined = vdrug;
                                visit.ArtDosageCombined = vw.Cells[r, 6].Value.ToString();
                                
                                visit.ArtDrugName1 = visit.ArtDrugCombined;
                                visit.ArtDrugDose1 = visit.ArtDosageCombined;
                                if (vw.Cells[r, 36].Value != null)
                                    visit.ArtReason = int.Parse(vw.Cells[r, 36].Value.ToString());
                            }                            
                        }

                        if (vw.Cells[r, 25].Value != null)
                            visit.ArtReason = int.Parse(vw.Cells[r, 25].Value.ToString());

                        try
                        {
                            if (vw.Cells[r, 8].Value != null)
                                visit.CD4 = int.Parse(vw.Cells[r, 8].Value.ToString());
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine(r);
                        }
                        if (vw.Cells[r, 9].Value != null && vw.Cells[r, 9].Value != "")
                            visit.VL = int.Parse(vw.Cells[r, 9].Value.ToString());
                        if (vw.Cells[r, 26].Value != null)
                            visit.Weight = decimal.Parse(vw.Cells[r, 26].Value.ToString());
                        if (vw.Cells[r, 30].Value != null)
                            visit.WHOStage = int.Parse(vw.Cells[r, 30].Value.ToString());
                        if (vw.Cells[r, 32].Value != null && vw.Cells[r, 32].Value.ToString().Trim().Length > 0)
                            visit.ARTAdherence = int.Parse(vw.Cells[r, 32].Value.ToString());

                        // TB
                        if (vw.Cells[r, 11].Value != null)
                        {
                            var tbStatus = vw.Cells[r, 11].Value.ToString().ToUpper();
                            if (tbStatus == "YES" && vw.Cells[r, 14].Value != null)
                            {
                                int tbsDt = 0;
                                if (int.TryParse(vw.Cells[r, 14].Value.ToString(), out tbsDt))
                                    visit.TbStartDt = DateTime.FromOADate(tbsDt);
                                else
                                    visit.TbStartDt = DateTime.Parse(vw.Cells[r, 14].Value.ToString());

                                visit.TBStatus = GlobalVars.TB_TB;
                                if (!string.IsNullOrEmpty((string)vw.Cells[r, 12].Value) && vw.Cells[r, 12].ToString().ToLower().Contains("extra"))
                                {
                                    visit.TbClassification = 2;
                                }
                                else visit.TbClassification = 1;
                                visit.MdrTb = false;
                                
                                visit.TbDiagnosis = 1;
                                visit.TbDrugSensitivity = 1;

                                if(!string.IsNullOrEmpty((string)vw.Cells[r, 18].Value))
                                {
                                    if (vw.Cells[r, 18].ToString().ToLower().Contains("second"))
                                    {
                                        visit.TbRegimen = 4;
                                    }
                                    else if (vw.Cells[r, 18].ToString().ToLower().Contains("child"))
                                    {
                                        visit.TbRegimen = 3;
                                    }
                                    else if (vw.Cells[r, 18].ToString().ToLower().Contains("retreat"))
                                    {
                                        visit.TbRegimen = 2;
                                    }
                                    else visit.TbRegimen = 1;
                                }

                                if (vw.Cells[r, 15].Value != null)
                                    visit.TbTownship = vw.Cells[r, 15].Value.ToString().Trim();
                                //else  visit.TbTownship = "Pyay";

                                if (vw.Cells[r, 16].Value != null)
                                    visit.TbClinic = vw.Cells[r, 16].Value.ToString().Trim();
                                else
                                    visit.TbClinic = "TB";

                                if (vw.Cells[r, 17].Value != null)
                                    visit.TbNumber = vw.Cells[r, 17].Value.ToString().Trim();

                                if (vw.Cells[r, 20].Value != null)
                                {
                                    int tbdt = 0;
                                    if (int.TryParse(vw.Cells[r, 20].Value.ToString(), out tbdt))
                                        visit.TbStopDt = DateTime.FromOADate(tbdt);
                                    else
                                        visit.TbStopDt = DateTime.Parse(vw.Cells[r, 20].Value.ToString());
                                    
                                    if(!string.IsNullOrEmpty((string)vw.Cells[r, 19].Value))
                                    {
                                        if (vw.Cells[r, 19].ToString().ToLower().Contains("cure"))
                                        {
                                            visit.TbRegimen = 1;
                                        }
                                        else if (vw.Cells[r, 19].ToString().ToLower().Contains("ongoing"))
                                        {
                                            visit.TbRegimen = 8;
                                        }
                                        else if (vw.Cells[r, 19].ToString().ToLower().Contains("complete"))
                                        {
                                            visit.TbRegimen = 2;
                                        }
                                    }
                                }
                            }
                        }

                        // EOF
                        if (vw.Cells[r, 21].Value != null && vw.Cells[r, 21].Value != "")
                        {
                            var eofART = vw.Cells[r, 2].Value.ToString();
                            var pt = allPatients.FirstOrDefault(x => x.ArtId == eofART);
                            if (pt != null)
                            {
                                var outcome = new OutcomeModel();
                                outcome.PatientId = pt.PatientId.Value;
                                outcome.OutcomeType = int.Parse(vw.Cells[r, 21].Value.ToString());
                                int odt = 0;
                                if (int.TryParse(vw.Cells[r, 22].Value.ToString(), out odt))
                                    outcome.OutcomeDt = DateTime.FromOADate(odt);
                                else
                                    outcome.OutcomeDt = DateTime.Parse(vw.Cells[r, 22].Value.ToString());

                                db.InsertOrReplace(outcome);
                            }                            
                        }
                        
                        allVisits.Add(visit);
                    }
                }

                // Patient - Visit Match
                foreach (var pt in allPatients)
                {
                    var visitList = allVisits.Where(x => x.ArtDrugName5 == pt.ArtId).OrderBy(x => x.VisitDt).ToList();
                    bool isArtStarted = false;
                    string prevArtDrug = "";
                    int prevLine = 1;
                    foreach (var visit in visitList)
                    {
                        visit.PatientId = pt.PatientId.Value;
                        if (isArtStarted)
                        {
                            if (visit.ArtDrugCombined == null || visit.ArtDrugCombined.Length == 0)
                            {
                                visit.ArtDrugCombined = "";
                                visit.ArtChangeType = GlobalVars.ART_STOP;
                                if (visit.ArtReason == 0)
                                    visit.ArtReason = 1;
                            }
                            else if (visit.ArtDrugCombined == prevArtDrug)
                            {
                                visit.ArtChangeType = GlobalVars.ART_Tx;
                                visit.ArtLine = prevLine;
                            }
                            else
                            {

                                visit.ArtChangeType = GlobalVars.ART_SUB;
                                if (visit.ArtReason > 6 || visit.ArtDrugCombined.Contains("LPV/r") || visit.ArtDrugDispense5 != null)
                                {
                                    visit.ArtChangeType = GlobalVars.ART_SWITCH;
                                    prevLine = 2;                                    
                                }
                                visit.ArtLine = prevLine;
                                if (visit.ArtReason == 0)
                                    visit.ArtReason = 1;
                            }
                        }
                        // ART not started yet
                        else
                        {
                            if (visit.ArtDrugCombined == null || visit.ArtDrugCombined.Length == 0)
                            {
                                visit.ArtDrugCombined = "";
                                visit.ArtChangeType = GlobalVars.ART_PRE;
                            }
                            else if (visit.ArtDrugCombined.Length > 0)
                            {
                                visit.ArtChangeType = GlobalVars.ART_Tx;
                                visit.ArtLine = prevLine;
                                isArtStarted = true;
                            }
                        }
                        prevArtDrug = visit.ArtDrugCombined;
                        visit.ArtDrugName5 = "";
                        pt.ArtStartDt = visit.TbStopDt ?? null;
                        visit.TbStopDt = null;
                        db.InsertOrReplace(visit);
                    }
                    db.InsertOrReplace(pt);

                    foreach (var art in pt.ARTHistories)
                    {
                        art.PatientId = pt.PatientId.Value;
                        db.InsertOrReplace(art);
                    }
                }
            }
            MessageBox.Show("Legacy Excel is Imported.", "Legacy Import");
        }
    }
}
