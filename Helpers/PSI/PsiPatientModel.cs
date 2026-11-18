using OfficeOpenXml;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows.Navigation;

namespace OpenMRSLite.Helpers.PSI
{
    public class PsiPatientModel
    {
        [Description("Patient ID")]
        public int patientid { get; set; }
        public string psiPatientId { get; set; }
        [Description("nap reg no.")]
        public string NapId { get; set; }
        public string patientname { get; set; }
        public int age { get; set; }
        public string sex { get; set; }
        public string riskfactor { get; set; }
        public string phone { get; set; }
        public string address { get; set; }
        [Description("Pre-ART Tr-in")]
        public bool PreArtIn { get; set; }
        public string PreArtInStr { get; set; }
        [Description("ART Tr-in")]
        public bool ArtIn { get; set; }
        public string ArtInStr { get; set; }
        public string ArtClinicName { get; set; }
        public string clinicid { get; set; }
        public string uid { get; set; }
        [Description("HIV test date")]
        public DateTime? HivTestDt { get; set; }
        [Description("Initial ART date")]
        public DateTime? ArtInitDt { get; set; }
        public string initialRegimen { get; set; }

        public PsiPatientModel() { }

        public static List<PsiPatientModel> ToList (ExcelWorksheet ws)
        {
            List<PsiPatientModel> result = new List<PsiPatientModel>();
            var rowCount = ws.Dimension.End.Row;
            
            for (int i = 2; i <= rowCount; i++)
            {
                var pt = new PsiPatientModel();
                if (ws.Cells[i, 1].Text == "") break;
                //pt.patientid = Convert.ToInt32(ws.Cells[i, 1].Text);
                pt.psiPatientId = ws.Cells[i, 1].Text;
                pt.NapId = ws.Cells[i, 2].Text;
                pt.patientname = ws.Cells[i, 3].Text;
                pt.age = Convert.ToInt32(ws.Cells[i, 4].Value);
                pt.sex = ws.Cells[i, 5].Text;
                pt.riskfactor = ws.Cells[i, 6].Text;
                pt.phone = ws.Cells[i, 7].Text;
                pt.address = ws.Cells[i, 8].Text;
                
                var artText = ws.Cells[i, 10].Text;
                pt.ArtIn = (!string.IsNullOrEmpty(artText) && artText.ToLower().Contains("yes"));
                pt.ArtClinicName = artText;

                var preArtText = ws.Cells[i, 9].Text;
                pt.PreArtIn = (!string.IsNullOrEmpty(preArtText) && preArtText.ToLower().Contains("yes"));
                if (!pt.ArtIn) pt.ArtClinicName = preArtText;

                pt.clinicid = ws.Cells[i, 11].Text;
                pt.uid = ws.Cells[i, 12].Text;

                var hivTestDt = ws.Cells[i, 13];
                if (hivTestDt.Text != "")
                {
                    string sDate = (hivTestDt as ExcelRange).Value.ToString();
                    double date = double.Parse(sDate);
                    pt.HivTestDt = DateTime.FromOADate(date).Date;
                }

                var artDt = ws.Cells[i, 14];
                if (artDt.Text != "")
                {
                    string sDate = (artDt as ExcelRange).Value.ToString();
                    double date = double.Parse(sDate);
                    pt.ArtInitDt = DateTime.FromOADate(date).Date;
                }
                pt.initialRegimen = ws.Cells[i, 15].Text;
                result.Add(pt);
            }
            return result;
        }
    }
}
