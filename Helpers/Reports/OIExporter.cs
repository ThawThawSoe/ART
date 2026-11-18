using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OfficeOpenXml;
using OpenMRSLite.DAL;
using OpenMRSLite.Models.Local;
using System.Text;
using System.Threading.Tasks;

namespace OpenMRSLite.Helpers.Reports
{
    public class OIExporter
    {
        private string outputFileName;
        private int Year;
        private string siteName;
        
        public OIExporter(string fileName, int year, string siteName = "")
        {
            this.outputFileName = fileName;
            this.Year = year;
            this.siteName = siteName;
        }

        public bool save()
        {
            string templatePath = "./OIExcel.xlsx";
            FileInfo fi = new FileInfo(templatePath);
            if (!File.Exists(templatePath))
                return false;
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            var db = LocalDb.Instance.db;
            DateTime lastDayOfYear = new DateTime(Year, 12, 31);
            using (var p = new ExcelPackage(fi))
            {
                ExcelWorksheet lv = p.Workbook.Worksheets[0];
                var allVisits = db.Table<VisitModel>().ToList();
                var allOutcomes = db.Table<OutcomeModel>().ToList();
                var outcomes = allOutcomes.Where(x => x.OutcomeReportDt.HasValue && x.OutcomeReportDt.Value.Year <= Year).ToList();
                var oiVisitList = allVisits.Where(x => x.VisitDt.Year == Year && !string.IsNullOrEmpty(x.OI)).OrderBy(x => x.VisitDt).ToList().GroupBy(
                                        x => x.PatientId,
                                        (key, g) => new { patientId = key, visits = g.ToList() }
                                    ).ToList();

                var oiPatients = oiVisitList.Select(x => x.patientId).Distinct();
                //var appointPatients = db.Table<VisitModel>().Where(x => x.NextVisitDt >= appointDt && x.NextVisitDt <= appointEndDt).OrderBy(x=> x.NextVisitDt).Select(x => x.PatientId).ToList();
                var patients = db.Table<PatientModel>().ToList().Where(x => oiPatients.Contains(x.PatientId.Value)).OrderBy(x => x.Name).ToList();
                if (GlobalConst.MultipleSite && !string.IsNullOrEmpty(siteName))
                    patients = patients.Where(x => x.SiteName == siteName).ToList();
                
                int rowCount = 2;
                int ptCount = 0;
                #region Visit
                foreach (var visit in oiVisitList)
                {
                    int r = rowCount;
                    var patient = patients.Where(x => x.PatientId == visit.patientId).FirstOrDefault();
                    var firstVisit = allVisits.Where(x => x.PatientId == visit.patientId).OrderBy(x => x.VisitDt).FirstOrDefault();
                    var firstArtVisit = allVisits.Where(x => x.PatientId == visit.patientId && !string.IsNullOrEmpty(x.ArtDrugCombined)).OrderBy(x => x.VisitDt).FirstOrDefault();
                    var lastVisit = allVisits.Where(x => x.PatientId == visit.patientId && x.VisitDt.Year == Year).OrderByDescending(x => x.VisitDt).FirstOrDefault();

                    foreach (var vt in visit.visits)
                    {
                        int splitRow = rowCount;
                        if (vt.OI.Contains(","))
                        {
                            var str = vt.OI.Split(',');
                            foreach (var s in str)
                            {
                                lv.Cells[splitRow, 23].Value = vt.VisitDt;
                                lv.Cells[splitRow, 24].Value = GlobalVars.oiDcit[s];
                                splitRow++;
                            }
                        }                                                                                                                                                                                                                        
                        else
                        {
                            lv.Cells[splitRow, 23].Value = vt.VisitDt;
                            lv.Cells[splitRow, 24].Value = GlobalVars.oiDcit[vt.OI];
                            splitRow++;
                        }
                        rowCount = splitRow;
                    }

                    int endRow = rowCount - 1;
                    lv.Cells[r, 1, endRow, 1].Merge = true;
                    lv.Cells[r, 2, endRow, 2].Merge = true;
                    lv.Cells[r, 3, endRow, 3].Merge = true;
                    lv.Cells[r, 4, endRow, 4].Merge = true;
                    lv.Cells[r, 5, endRow, 5].Merge = true;
                    lv.Cells[r, 6, endRow, 6].Merge = true;
                    lv.Cells[r, 7, endRow, 7].Merge = true;
                    lv.Cells[r, 8, endRow, 8].Merge = true;
                    lv.Cells[r, 9, endRow, 9].Merge = true;
                    lv.Cells[r, 10, endRow, 10].Merge = true;
                    lv.Cells[r, 11, endRow, 11].Merge = true;
                    lv.Cells[r, 12, endRow, 12].Merge = true;
                    lv.Cells[r, 13, endRow, 13].Merge = true;
                    lv.Cells[r, 14, endRow, 14].Merge = true;
                    lv.Cells[r, 15, endRow, 15].Merge = true;
                    lv.Cells[r, 16, endRow, 16].Merge = true;
                    lv.Cells[r, 17, endRow, 17].Merge = true;
                    lv.Cells[r, 18, endRow, 18].Merge = true;
                    lv.Cells[r, 19, endRow, 19].Merge = true;
                    lv.Cells[r, 20, endRow, 20].Merge = true;
                    lv.Cells[r, 21, endRow, 21].Merge = true;
                    lv.Cells[r, 22, endRow, 22].Merge = true;

                    lv.Cells[r, 1].Value = ptCount + 1;

                    lv.Cells[r, 2].Value = patient.SiteName;
                    lv.Cells[r, 3].Value = patient.Name;
                    lv.Cells[r, 4].Value = patient.ArtId;
                    lv.Cells[r, 5].Value = patient.IngoId;
                    lv.Cells[r, 6].Value = patient.IngoName;
                    lv.Cells[r, 7].Value = patient.DOB;
                    if (firstVisit != null && firstVisit.VisitDt < DateTime.Now)
                        lv.Cells[r, 8].Value = new DateTime(firstVisit.VisitDt.Subtract(patient.DOB).Ticks).Year;
                    if (patient.DOB < DateTime.Now)
                        lv.Cells[r, 9].Value = new DateTime(DateTime.Now.Subtract(patient.DOB).Ticks).Year;
                    lv.Cells[r, 10].Value = patient.Gender == 1 ? "M" : "F";
                    lv.Cells[r, 11].Value = lastVisit.Weight;
                    if(lastVisit.Height !=0 ) lv.Cells[r, 12].Value = lastVisit.Height;
                    lv.Cells[r, 13].Value = lastVisit.WHOStage;
                    lv.Cells[r, 14].Value = lastVisit.CPT ? "Yes" : "No";
                    lv.Cells[r, 15].Value = !string.IsNullOrEmpty(patient.ArtStartRegimen) ? patient.ArtStartRegimen : firstArtVisit.ArtDrugCombined;
                    lv.Cells[r, 16].Value = lastVisit.ArtDrugCombined;
                    lv.Cells[r, 17].Value = patient.ArtStartDt; 
                    lv.Cells[r, 18].Value = firstVisit.VisitDt;
                    lv.Cells[r, 19].Value = patient.TransferInDt;
                    lv.Cells[r, 20].Value = lastVisit.VisitDt;
                    lv.Cells[r, 21].Value = lastVisit.NextVisitDt;
                    lv.Cells[r, 22].Value = patient.CheckStatus(lastVisit, outcomes.Where(x=> x.PatientId==patient.PatientId).OrderByDescending(x=>x.OutcomeReportDt).FirstOrDefault(),lastDayOfYear);

                    ptCount++;
                }
                #endregion

                //Instead of converting to bytes, you could also use FileInfo
                FileInfo newFi = new FileInfo(outputFileName);
                p.SaveAs(newFi);
            }

            return true;
        }



        /*var patient = patients.Where(x => x.PatientId == vt.PatientId).FirstOrDefault();

        lv.Cells[r, 13].Value = vt.ArtDrugCombined;
        lv.Cells[r, 14].Value = vt.VisitDt;
        List<string> convertStr = new List<string>();
        if (vt.OI.Contains(","))
        {
            var str = vt.OI.Split(',');
            foreach(var s in str)
            {
                convertStr.Add(GlobalVars.oiDcit[s]);
            }
        }
        else
        {
            convertStr.Add(GlobalVars.oiDcit[vt.OI]);
        }
        lv.Cells[r, 15].Value = string.Join(",",convertStr);
        */
    }
}
