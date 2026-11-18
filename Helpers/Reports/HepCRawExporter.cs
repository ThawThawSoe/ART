using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OfficeOpenXml;
using OpenMRSLite.DAL;
using OpenMRSLite.Models.Local;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using OfficeOpenXml.FormulaParsing.Excel.Functions.DateTime.Workdays;
using System.Net.NetworkInformation;
using System.Globalization;
using OpenMRSLite.Helpers.NAP;
using System.Windows.Media;
using System.Runtime.InteropServices.ComTypes;
using SQLiteNetExtensions.Exceptions;
using Syncfusion.UI.Xaml.Charts;
using OfficeOpenXml.Drawing.Slicer.Style;

namespace OpenMRSLite.Helpers.Reports
{
    public class HepCRawExporter
    {
        private string outputFileName;
        private DateTime dpRawHepCFromDate;
        private DateTime dpRawHepCToDate;
        private string siteName;
        public HepCRawExporter(string fileName, DateTime df, DateTime dt, string siteName = "")
        {
            this.outputFileName = fileName;
            this.dpRawHepCFromDate = df;
            this.dpRawHepCToDate = dt;
            this.siteName = siteName;
        }
        public bool save()
        {
            string templatePath = "./HepCRawExcel.xlsx";
            FileInfo fi = new FileInfo(templatePath);
            if (!File.Exists(templatePath))
                return false;
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            var db = LocalDb.Instance.db;
            using (var p = new ExcelPackage(fi))
            {
                var wb = p.Workbook;
                ExcelWorksheet lv = wb.Worksheets["HepCRawData"];

                if (GlobalConst.MultipleSite)
                    lv.Cells[6, 2].Value = siteName;
                else
                    lv.Cells[6, 2].Value = GlobalConst.SiteName;
                lv.Cells[8, 3].Value = this.dpRawHepCFromDate;
                lv.Cells[8, 5].Value = this.dpRawHepCToDate;

                var allPatients = db.Table<PatientModel>().ToList();
                if (GlobalConst.MultipleSite && !string.IsNullOrEmpty(siteName))
                    allPatients = allPatients.Where(x => x.SiteName == siteName).ToList();

                int startRow = 11;
                var validPatients = allPatients.Where(x => x.HepCTreatRegNo != null).ToList();
                #region Baseline
                for (int i = 0; i < validPatients.Count; i++)
                {
                    var patient = validPatients[i];
                    var visits = db.Table<VisitModel>().Where(x => x.PatientId == patient.PatientId).OrderByDescending(x => x.VisitDt).FirstOrDefault();
                    var hepCModel = db.Table<HepCModel>().Where(x => x.PatientId == patient.PatientId && x.TreatIniDate >= dpRawHepCFromDate && x.TreatIniDate <= dpRawHepCToDate).FirstOrDefault();

                    if (hepCModel != null)
                    {
                        var r = i + startRow;
                        lv.Cells[r, 1].Value = i + 1;
                        lv.Cells[r, 2].Value = patient.Name;
                        lv.Cells[r, 3].Value = hepCModel.HepCTreatRegNo;
                        lv.Cells[r, 4].Value = patient.PatientPhoneNo;
                        if (patient.DOB < DateTime.Now)
                            lv.Cells[r, 5].Value = new DateTime(DateTime.Now.Subtract(patient.DOB).Ticks).Year;
                        lv.Cells[r, 6].Value = patient.Gender == 1 ? "M" : "F";
                        lv.Cells[r, 7].Value = patient.Employed == true ? "Employee" : " Unemployed";
                        lv.Cells[r, 8].Value = patient.Township;
                        lv.Cells[r, 9].Value = patient.Region;
                        lv.Cells[r, 10].Value = hepCModel.AntiHcvTestDate;
                        lv.Cells[r, 11].Value = hepCModel.HcvRnaTestDate;
                        lv.Cells[r, 12].Value = hepCModel.TreatOutDate;
                        lv.Cells[r, 13].Value = hepCModel.HcvRnaResultDate;
                        if (hepCModel.IniTreaDuration == 1 || hepCModel.IniTreaDuration == 2)
                        {
                            int duration = 0;
                            if (hepCModel.IniTreaDuration == 1)
                            {
                                duration = 12;
                            }
                            else
                            {
                                duration = 24;
                            }
                            DateTime newDate = (DateTime)hepCModel.TreatIniDate;
                            int daysToAdd = duration * 7 + 84;
                            newDate = newDate.AddDays(daysToAdd);
                            lv.Cells[r, 14].Value = newDate;
                        }
                        else
                        {
                            lv.Cells[r, 14].Value = "-";
                        }

                        if (hepCModel.HbsAgResult == 1 || hepCModel.HbsAgResult == 2 || hepCModel.AntiHcvResult == 1 || hepCModel.AntiHcvResult == 2)
                        {
                            lv.Cells[r, 15].Value = hepCModel.HbsAgResult == 1 ? "Positive" : "Negative";
                            lv.Cells[r, 17].Value = hepCModel.AntiHcvResult == 1 ? "Positive" : "Negative";
                        }
                        lv.Cells[r, 18].Value = (hepCModel.HcvRnaResult == 1 || hepCModel.HcvRnaResult == 2)
                                                ? (hepCModel.HcvRnaResult == 1 ? "Detected" : "Not Detected")
                                                : (hepCModel.HcvRnaResult == 3 ? "-" : "-");

                        lv.Cells[r, 19].Value = (hepCModel.HCV_VL_Test == 1 || hepCModel.HCV_VL_Test == 2)
                                               ? (hepCModel.HCV_VL_Test == 1 ? "Detected" : "Not Detected")
                                               : (hepCModel.HCV_VL_Test == 3 ? "-" : "-");
                        lv.Cells[r, 20].Value = hepCModel.AST;
                        lv.Cells[r, 21].Value = hepCModel.Platelets;

                        if (visits == null)
                            continue;
                        lv.Cells[r, 22].Value = "-";
                        lv.Cells[r, 23].Value = "-";
                        lv.Cells[r, 24].Value = "-";
                        lv.Cells[r, 25].Value = hepCModel.ApriScore;
                        lv.Cells[r, 26].Value = "-";
                        lv.Cells[r, 27].Value = "-";
                        if (hepCModel.CirrStatus == 2 || hepCModel.CirrStatus == 3)
                        {
                            lv.Cells[r, 28].Value = "Yes";
                        }
                        else
                        {
                            lv.Cells[r, 28].Value = "No";
                        }
                        lv.Cells[r, 29].Value = hepCModel.CirrStatus == 2 ? "Yes" : "No";
                        lv.Cells[r, 30].Value = hepCModel.CirrStatus == 3 ? "Yes" : "No";
                        lv.Cells[r, 31].Value = (hepCModel.HepaStatus == 1 || hepCModel.HepaStatus == 2)
                                                ? (hepCModel.HepaStatus == 1 ? "Yes" : "No")
                                                : (hepCModel.HepaStatus == 3 ? "Family History" : "Unknown");
                        if (hepCModel.HcvRnaResult == 1)
                        {
                            lv.Cells[r, 16].Value = patient.ArtId != null ? "Positive" : "Negative";
                            lv.Cells[r, 32].Value = hepCModel.HbsAgResult == 1 ? "Yes" : "No";
                            lv.Cells[r, 33].Value = patient.ArtId != null ? "Yes" : "No";
                            lv.Cells[r, 34].Value = hepCModel.TBStatus == 1 ? "Yes" : " No";
                            if (patient.ArtId != null)
                            {
                                lv.Cells[r, 35].Value = hepCModel.HbsAgResult == 1 ? "Yes" : "No";
                            }

                        }
                        lv.Cells[r, 36].Value = (patient.CurrentStatus == 4 || patient.CurrentStatus == 5)
                                         ? (patient.CurrentStatus == 4 ? "Regular" : "Missing")
                                             : (patient.CurrentStatus == 2
                                                 ? "LFU"
                                                 : (patient.CurrentStatus == 3
                                                     ? "Transfer Out"
                                                     : (patient.CurrentStatus == 1
                                                         ? "Death"
                                                              : "Unknown")));
                        lv.Cells[r, 37].Value = patient.CurrentArtRegimen;
                        lv.Cells[r, 38].Value = (visits.TBStatus == 1 || visits.TBStatus == 2)
                                               ? (visits.TBStatus == 1 ? "No TB" : "TB")
                                               : (visits.TBStatus == 3 ? "Not Done" : "-");

                        lv.Cells[r, 39].Value = (visits.TbRegimen == 1) ? "Initial Regimen" :
                                              (visits.TbRegimen == 2) ? "Retreatment" :
                                              (visits.TbRegimen == 3) ? "Childhood" :
                                              (visits.TbRegimen == 4) ? "Second Line Drug" :
                                              "-";

                        lv.Cells[r, 40].Value = " -";
                        lv.Cells[r, 41].Value = " -";
                        lv.Cells[r, 42].Value = hepCModel.TreatIniDate;
                        lv.Cells[r, 43].Value = (hepCModel.IniTreatRegi == 1 || hepCModel.IniTreatRegi == 2)
                                            ? (hepCModel.IniTreatRegi == 1 ? "DCV/SOF" : "LDV/SOF")
                                            : (hepCModel.IniTreatRegi == 3
                                                    ? "DCV/SOF+RBV"
                                                    : (hepCModel.IniTreatRegi == 4
                                                        ? "LDV/SOF+RBV"
                                                        : (hepCModel.IniTreatRegi == 5
                                                            ? "VEL/SOF"
                                                                        : "-")));
                        lv.Cells[r, 44].Value = (hepCModel.IniTreaDuration == 1 || hepCModel.IniTreaDuration == 2)
                                                ? (hepCModel.IniTreaDuration == 1 ? "12" : "24")
                                                : (hepCModel.IniTreaDuration == 3 ? "Prophylaxis" : "0");
                        Dictionary<int, string> iniDosages = new Dictionary<int, string>
                                                    {
                                                        {1,"400mg+30mg"},
                                                        {2,"400mg+60mg"},
                                                        {3,"400mg+90mg"},
                                                        {4,"400mg+60mg+400mg"},
                                                        {5,"400mg+60mg+600mg"},
                                                        {6,"400mg+60mg+800mg"},
                                                        {7,"400mg+60mg+1000mg"},
                                                        {8,"400mg+60mg+1200mg"},
                                                        {9,"400mg+100mg"},
                                                        {10,"400mg+100mg+400mg"},
                                                        {11,"400mg+100mg+600mg" },
                                                        {12,"400mg+100mg+800mg"},
                                                        {13,"400mg+100mg+1000mg" },
                                                        {14,"400mg+100mg+1200mg"},
                                                        {15,"Other"},
                                                    };
                        string iniDosage;
                        if (iniDosages.TryGetValue(hepCModel.IniDosage, out iniDosage))
                        {
                            lv.Cells[r, 45].Value = iniDosage;
                        }
                        else
                        {
                            lv.Cells[r, 45].Value = "Unknown";
                        }
                        lv.Cells[r, 46].Value = "-";
                        if (hepCModel.TreatCompDate != null)
                        {
                            lv.Cells[r, 47].Value = hepCModel.TreatCompDate;
                        }
                        else
                        {
                            if (hepCModel.IniTreaDuration == 1 || hepCModel.IniTreaDuration == 2)
                            {
                                int duration = 0;
                                if (hepCModel.IniTreaDuration == 1)
                                {
                                    duration = 12;
                                }
                                else
                                {
                                    duration = 24;
                                }
                                DateTime newDate = (DateTime)hepCModel.TreatIniDate;
                                int daysToAdd = duration * 7;
                                newDate = newDate.AddDays(daysToAdd);
                                lv.Cells[r, 47].Value = newDate;
                            }
                            else
                            {
                                lv.Cells[r, 47].Value = "-";
                            }
                        }
                        lv.Cells[r, 48].Value = (hepCModel.TreatOutcome == 1 || hepCModel.TreatOutcome == 2)
                                           ? (hepCModel.TreatOutcome == 1 ? "SVR Achieved" : "Did Not Achieve SVR")
                                           : (hepCModel.TreatOutcome == 3
                                               ? "Treatment Defaulter"
                                               : (hepCModel.TreatOutcome == 4
                                                   ? "Treatment Discontinued"
                                                   : (hepCModel.TreatOutcome == 5
                                                       ? "Treatment Completed and SVR Not Done"
                                                       : (hepCModel.TreatOutcome == 6
                                                           ? "Death Attributable to HCV"
                                                           : (hepCModel.TreatOutcome == 7
                                                               ? "Death Attributable to other causes"
                                                                : "Unknown")))));
                        lv.Cells[r, 49].Value = hepCModel.BloodTransfusion == true ? "Yes" : " No";
                        lv.Cells[r, 50].Value = hepCModel.Renaldialysis == true ? "Yes" : " No";
                        lv.Cells[r, 51].Value = hepCModel.Sugery == true ? "Yes" : " No";
                        lv.Cells[r, 52].Value = hepCModel.Dentalreatment == true ? "Yes" : " No";
                        lv.Cells[r, 53].Value = hepCModel.Tatooing == true ? "Yes" : " No";

                        if (patient.RiskFactor == 8 || patient.RiskFactor2 == 8)
                        {
                            lv.Cells[r, 54].Value = "Yes";
                        }
                        else
                        {
                            lv.Cells[r, 54].Value = hepCModel.PeoplewhoInjectDrugs == true ? "Yes" : " No";
                        }
                        lv.Cells[r, 55].Value = hepCModel.UnsafeSex == true ? "Yes" : " No";
                        lv.Cells[r, 56].Value = hepCModel.FamilyInfection == true ? "Yes" : " No";
                        lv.Cells[r, 57].Value = hepCModel.Unknown == true ? "Yes" : " No";
                        lv.Cells[r, 58].Value = hepCModel.HepC_Msm == true ? "Yes" : " No";
                        lv.Cells[r, 59].Value = hepCModel.SexWorker == true ? "Yes" : " No";
                        lv.Cells[r, 60].Value = hepCModel.HepCPeoplinjectdrugs == true ? "Yes" : " No";
                        lv.Cells[r, 61].Value = hepCModel.PLHIV == true ? "Yes" : " No";
                        lv.Cells[r, 62].Value = hepCModel.HealthCareWorker == true ? "Yes" : " No";
                        lv.Cells[r, 63].Value = hepCModel.Unknown == true ? "Yes" : " No";
                        lv.Cells[r, 64].Value = hepCModel.Fatigue == true ? "Yes" : " No";
                        lv.Cells[r, 65].Value = hepCModel.Headache == true ? "Yes" : " No";
                        lv.Cells[r, 66].Value = hepCModel.Nausea == true ? "Yes" : " No";
                        lv.Cells[r, 67].Value = hepCModel.Diarrhoea == true ? "Yes" : " No";
                        lv.Cells[r, 68].Value = hepCModel.Poor_Appetite == true ? "Yes" : " No";
                        lv.Cells[r, 69].Value = hepCModel.Pruritus == true ? "Yes" : " No";
                        lv.Cells[r, 70].Value = hepCModel.Rash == true ? "Yes" : " No";
                        lv.Cells[r, 71].Value = hepCModel.Insomnia == true ? "Yes" : " No";
                        lv.Cells[r, 72].Value = hepCModel.Muscle_Pain == true ? "Yes" : " No";
                        lv.Cells[r, 73].Value = hepCModel.Nil == true ? "Yes" : " No";
                        lv.Cells[r, 74].Value = hepCModel.DiabetesMellitus == true ? "Yes" : " No";
                        lv.Cells[r, 75].Value = patient.Alcoholism == 1 ? "Yes" : " No";
                        lv.Cells[r, 76].Value = hepCModel.MentalHealthDisorders == true ? "Yes" : " No";
                        lv.Cells[r, 77].Value = hepCModel.nash == true ? "Yes" : " No";
                        lv.Cells[r, 78].Value = hepCModel.ChronicKidneyDisease == true ? "Yes" : " No";
                        lv.Cells[r, 79].Value = hepCModel.Cancer == true ? "Yes" : " No";
                        lv.Cells[r, 80].Value = hepCModel.AutoimmuneDisorders == true ? "Yes" : " No";
                        lv.Cells[r, 81].Value = hepCModel.Hypertension == true ? "Yes" : " No";
                        lv.Cells[r, 82].Value = hepCModel.HepC_Como_Other == true ? "Yes" : " No";
                    }
                    else
                    {

                    }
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
