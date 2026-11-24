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
    public class AppointmentExporter
    {
        private string outputFileName;
        private DateTime appointDt;
        private DateTime appointEndDt;
        private string siteName;
        
        public AppointmentExporter(string fileName, DateTime dt, DateTime endDt, string siteName = "")
        {
            this.outputFileName = fileName;
            this.appointDt = dt;
            this.appointEndDt = endDt;
            this.siteName = siteName;
        }

        internal List<PatientModel> GetAppointments(out List<VisitModel> allVisits,
            out Dictionary<int, VisitModel> appointments)
        {
            var db = LocalDb.Instance.db;
            allVisits = db.Table<VisitModel>().ToList();
            var visitsByPatient = allVisits.OrderByDescending(visit => visit.VisitDt)
                .GroupBy(visit => visit.PatientId)
                .Select(visits => visits.First())
                .Where(visit => visit.NextVisitDt >= appointDt && visit.NextVisitDt <= appointEndDt)
                .ToDictionary(visit => visit.PatientId);
            appointments = visitsByPatient;
            var patients = db.Table<PatientModel>().ToList()
                .Where(patient => patient.PatientId.HasValue && visitsByPatient.ContainsKey(patient.PatientId.Value));
            if (GlobalConst.MultipleSite && !string.IsNullOrEmpty(siteName))
                patients = patients.Where(patient => patient.SiteName == siteName);
            return patients.OrderBy(patient => patient.Name).ToList();
        }

        public bool save()
        {
            string templatePath = "./AppointmentPatient.xlsx";
            FileInfo fi = new FileInfo(templatePath);
            if (!File.Exists(templatePath))
                return false;
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using (var p = new ExcelPackage(fi))
            {
                ExcelWorksheet lv = p.Workbook.Worksheets[0];
                var patients = GetAppointments(out var allVisits, out var appointments);
                int startRow = 2;
                
                #region Baseline
                for (int i = 0; i < patients.Count; i++)
                {
                    var patient = patients[i];
                    var lastVisit = appointments[patient.PatientId.Value];

                    var firstVisit = allVisits.Where(x => x.PatientId == patient.PatientId)
                        .OrderBy(x => x.VisitDt).FirstOrDefault();
                    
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

                    lv.Cells[r, 12].Value = lastVisit.ArtDrugCombined;

                    lv.Cells[r, 13].Value = lastVisit.VisitDt;
                    lv.Cells[r, 14].Value = lastVisit.NextVisitDt;
                    lv.Cells[r, 15].Value = firstVisit.VisitDt;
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
