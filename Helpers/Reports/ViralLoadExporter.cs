using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OfficeOpenXml;
using OpenMRSLite.DAL;
using OpenMRSLite.Models.Local;
using System.Text;
using System.Threading.Tasks;
using OfficeOpenXml.Drawing.Slicer.Style;

namespace OpenMRSLite.Helpers.Reports
{
    public class ViralLoadExporter
    {
        private string outputFileName;
        private DateTime startDt;
        private DateTime endDt;
        private string siteName;
        private string filter;
        public const string DATE_FORMAT = "dd-MMM-yyyy";

        public ViralLoadExporter(string fileName, DateTime startDt, DateTime endDt, string siteName = "", string filter = "")
        {
            this.outputFileName = fileName;
            this.startDt = startDt;
            this.endDt = endDt;
            this.siteName = siteName;
            this.filter = filter;
        }

        public bool save()
        {
            string templatePath = "./ViralLoadExcel.xlsx";
            FileInfo fi = new FileInfo(templatePath);
            if (!File.Exists(templatePath))
                return false;
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            var db = LocalDb.Instance.db;
            using (var p = new ExcelPackage(fi))
            {
                ExcelWorksheet lv = p.Workbook.Worksheets[0];
                List<VisitModel> allVisits;
                if (filter.Equals("result"))
                {
                    allVisits = db.Table<VisitModel>().Where(x => x.VLResultDt >= startDt && x.VLResultDt <= endDt).ToList();
                }
                else
                {
                    allVisits = db.Table<VisitModel>().Where(x => x.VLSampleCollectDt >= startDt && x.VLSampleCollectDt <= endDt).ToList();
                }

                var vlPatients = allVisits.GroupBy(x => x.PatientId).Select(x => x.Key).ToList();
                var patients = db.Table<PatientModel>().ToList().Where(x => vlPatients.Contains(x.PatientId.Value)).OrderBy(x => x.Name).ToList();
                if (GlobalConst.MultipleSite && !string.IsNullOrEmpty(siteName))
                    patients = patients.Where(x => x.SiteName == siteName).ToList();


                int startRow = 2;
                int rowCount = 0;

                foreach (var patient in patients)
                {
                    var ptVisits = allVisits.Where(x => x.PatientId == patient.PatientId).OrderBy(x => x.VisitDt).ToList();
                    foreach (var visit in ptVisits)
                    {
                        var r = rowCount + startRow;
                        lv.Cells[r, 1].Value = rowCount + 1;
                        lv.Cells[r, 2].Value = patient.SiteName;
                        lv.Cells[r, 3].Value = patient.Name;
                        lv.Cells[r, 4].Value = patient.ArtId;
                        lv.Cells[r, 5].Value = patient.IngoId;
                        if (patient.DOB < DateTime.Now)
                            lv.Cells[r, 6].Value = new DateTime(DateTime.Now.Subtract(patient.DOB).Ticks).Year;
                        lv.Cells[r, 7].Value = patient.Gender == 1 ? "M" : "F";
                        lv.Cells[r, 8].Value = patient.Township;
                        lv.Cells[r, 9].Value = patient.Address;
                        lv.Cells[r, 10].Value = patient.PatientPhoneNo;

                        if (patient.ArtStartDt != null && patient.ArtStartDt.HasValue) lv.Cells[r, 11].Value = patient.ArtStartDt.Value.Date.ToString(DATE_FORMAT);
                        else lv.Cells[r, 11].Value = "";

                        lv.Cells[r, 12].Value = visit.ArtDrugCombined;
                        lv.Cells[r, 13].Value = visit.ArtDosageCombined;
                        lv.Cells[r, 14].Value = visit.VisitDt.ToString(DATE_FORMAT);

                        if (visit.VLSampleCollectDt != null && visit.VLSampleCollectDt.HasValue) lv.Cells[r, 15].Value = visit.VLSampleCollectDt.Value.ToString(DATE_FORMAT);
                        else lv.Cells[r, 15].Value = "";
                        lv.Cells[r, 16].Value = visit.VL;
                        if (visit.VLResultDt != null && visit.VLResultDt.HasValue) lv.Cells[r, 17].Value = visit.VLResultDt.Value.ToString(DATE_FORMAT);
                        else lv.Cells[r, 17].Value = "";

                        if (visit.CD4SampleCollectDt != null && visit.CD4SampleCollectDt.HasValue) lv.Cells[r, 18].Value = visit.CD4SampleCollectDt.Value.ToString(DATE_FORMAT);
                        else lv.Cells[r, 18].Value = "";
                        lv.Cells[r, 19].Value = visit.CD4;
                        if (visit.CD4ResultDt != null && visit.CD4ResultDt.HasValue) lv.Cells[r, 20].Value = visit.CD4ResultDt.Value.ToString(DATE_FORMAT);
                        else lv.Cells[r, 20].Value = "";

                        if (patient.CurrentStatus == 4){
                            lv.Cells[r, 21].Value = "Ongoing";
                        }
                        else if (patient.CurrentStatus == 3) {
                            lv.Cells[r, 21].Value = "T-Out";
                        }
                        else if (patient.CurrentStatus == 2)
                        {
                            lv.Cells[r, 21].Value = "Lost To Follow_Up";
                        }
                        else if (patient.CurrentStatus == 1)
                        {
                            lv.Cells[r, 21].Value = "Death";
                        }
                        else{
                            lv.Cells[r, 21].Value = "Others";
                        }                       
                        rowCount++;
                    }
                }
                //Instead of converting to bytes, you could also use FileInfo
                FileInfo newFi = new FileInfo(outputFileName);
                p.SaveAs(newFi);
            }

            return true;
        }
    }
}
