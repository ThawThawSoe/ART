using OfficeOpenXml;
using OpenMRSLite.DAL;
using OpenMRSLite.Models.Local;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;

namespace OpenMRSLite.Helpers.Reports
{
    public class AppForForecastExporter
    {
        private string outputFileName;
        private DateTime appointDt;
        private string siteName;
        public const string DATE_FORMAT = "dd-MMM-yyyy";

        public AppForForecastExporter(string fileName, DateTime dt, string siteName = "")
        {
            this.outputFileName = fileName;
            this.appointDt = dt;
            this.siteName = siteName;
        }

        public void GenerateReport()
        {
            try
            {
                var ptList = GetPatientList();
                Save(ptList);
                MessageBox.Show("Forecasting Appointment List is successfully exported.", "OpenMRS Reports");
            }
            catch (Exception ex)
            {
                //MessageBox.Show(ex.ToString(), "Forecasting Appointment List Error");
                Debug.WriteLine(ex.ToString(), "Forecasting Appointment List Error");
            }
        }

        public Dictionary<DateTime, List<PatientModel>> GetPatientList()
        {
            Dictionary<DateTime, List<PatientModel>> tableModel = new Dictionary<DateTime, List<PatientModel>>();

            var db = LocalDb.Instance.db;
            var searchDate = appointDt.Date;

            var allPatients = db.Table<PatientModel>().ToList();
            var visitList = db.Table<VisitModel>().ToList().Where(x => x.NextVisitDt.Date >= searchDate).ToList()
                                .OrderByDescending(x => x.VisitDt).ToList().GroupBy(
                                    x => x.PatientId,
                                    (key, g) => new { patientId = key, visits = g.FirstOrDefault() }
                                ).Select(x => x.visits).ToList();

            for (var i = 0; i < 17; i++)
            {
                List<PatientModel> data = new List<PatientModel>();
                var appointPatients = visitList.Where(x => x.NextVisitDt.Date == searchDate).Select(x => x.PatientId).ToList();
                var patients = allPatients.Where(x => appointPatients.Contains(x.PatientId.Value)).OrderBy(x => x.Name).ToList();
                foreach (var pt in patients)
                {
                    pt.LastVisitDate = visitList.Where(x => x.PatientId == pt.PatientId).Select(x => x.VisitDt).FirstOrDefault();
                    data.Add(pt);
                }
                tableModel.Add(searchDate, data);
                searchDate = searchDate.AddDays(7);
            }

            return tableModel;
        }
        public bool Save(Dictionary<DateTime, List<PatientModel>> dataList)
        {
            string templatePath = "./ReportForcecastAppointment.xlsx";
            FileInfo fi = new FileInfo(templatePath);
            if (!File.Exists(templatePath))
                return false;
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            int startRow = 2;

            using (var p = new ExcelPackage(fi))
            {
                ExcelWorksheet lv = p.Workbook.Worksheets[0];
                var wb = p.Workbook;
                ExcelWorksheet rp = wb.Worksheets["Appointment List (For Forecast)"];

                /*if (GlobalConst.MultipleSite)
                    rp.Cells[3, 6].Value = siteName;
                else
                    rp.Cells[3, 6].Value = GlobalConst.SiteName;*/

                #region Baseline
                for(int i = 0; i < dataList.Count; i++)
                {
                    rp.Cells[startRow, 2].Value = dataList.ElementAt(i).Key.ToString(DATE_FORMAT);
                    rp.Cells[startRow, 3].Value = dataList.ElementAt(i).Value.Count;
                    AddDetailSheet(wb, "Week - "+i, dataList.ElementAt(i).Key, dataList.ElementAt(i).Value);
                    startRow++;
                }
                #endregion

                //Instead of converting to bytes, you could also use FileInfo
                FileInfo newFi = new FileInfo(outputFileName);
                p.SaveAs(newFi);
            }

            return true;
        }

        private ExcelWorkbook AddDetailSheet(ExcelWorkbook wb, string name, DateTime appDt, List<PatientModel> data)
        {
            var ws = wb.Worksheets.Add(name);
            ws.Cells[1, 1].Value = string.Concat("Appointment Date: ",appDt.ToString(DATE_FORMAT));

            int i = 1;
            ws.Cells[2, i++].Value = "No.";
            ws.Cells[2, i++].Value = "Name";
            ws.Cells[2, i++].Value = "ART ID";
            ws.Cells[2, i++].Value = "INGO ID";
            ws.Cells[2, i++].Value = "DOB";
            ws.Cells[2, i++].Value = "Age";
            ws.Cells[2, i++].Value = "Gender";
            ws.Cells[2, i++].Value = "Address";
            ws.Cells[2, i++].Value = "Phone";
            ws.Cells[2, i++].Value = "Current Regimen";
            ws.Cells[2, i++].Value = "Last Visit Date";

            int counter = 3;
            int j = 1;
            int rowCount = 1;
            foreach (var pt in data)
            {
                ws.Cells[counter, j++].Value = rowCount++;
                ws.Cells[counter, j++].Value = pt.Name;
                ws.Cells[counter, j++].Value = pt.ArtId;
                ws.Cells[counter, j++].Value = pt.IngoId;
                if (pt.DOB != null)
                    ws.Cells[counter, j++].Value = pt.DOB.ToString(DATE_FORMAT);
                else ws.Cells[counter, j++].Value = "";

                if (pt.DOB < DateTime.Now)
                    ws.Cells[counter, j++].Value = new DateTime(DateTime.Now.Subtract(pt.DOB).Ticks).Year;
                else ws.Cells[counter, j++].Value = "";

                ws.Cells[counter, j++].Value = pt.Gender == 1 ? "M" : "F";
                ws.Cells[counter, j++].Value = pt.Address;
                ws.Cells[counter, j++].Value = pt.PatientPhoneNo;
                ws.Cells[counter, j++].Value = pt.CurrentArtLine;
                if (pt.LastVisitDate != null)
                    ws.Cells[counter, j++].Value = pt.LastVisitDate.ToString(DATE_FORMAT);
                else ws.Cells[counter, j++].Value = "";
                counter++;
                j = 1;
            }
            return wb;
        }
    }
}
