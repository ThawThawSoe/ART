using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenMRSLite.Helpers.PSI
{
    public class PsiLabModel
    {
        public int patientid { get; set; }
        public string psiPatientId { get; set; }
        public DateTime? labDate { get; set; }
        public string lab { get; set; }
        public string result { get; set; }
        public string vlReason { get; set; }
        public string specimenType { get; set; }
        public DateTime? specimenDate { get; set; }
        public PsiLabModel() { }

        public static List<PsiLabModel> ToList(ExcelWorksheet ws)
        {
            List<PsiLabModel> result = new List<PsiLabModel>();
            var rowCount = ws.Dimension.End.Row;

            for (int i = 2; i <= rowCount; i++)
            {
                var data = new PsiLabModel();
                if (ws.Cells[i, 1].Text == "") break;
                //data.patientid = Convert.ToInt32(ws.Cells[i, 1].Text);
                data.psiPatientId = ws.Cells[i, 1].Text;
                var labDte = ws.Cells[i, 2];
                if (!string.IsNullOrEmpty(labDte.Text))
                {
                    string labDt = (labDte as ExcelRange).Value.ToString();
                    double date = double.Parse(labDt);
                    data.labDate = DateTime.FromOADate(date).Date;
                }
                data.lab = ws.Cells[i, 3].Text;
                data.result = ws.Cells[i, 4].Text;
                data.vlReason = ws.Cells[i, 5].Text;
                data.specimenType = ws.Cells[i, 6].Text;

                var specDte = ws.Cells[i, 8];
                if (!string.IsNullOrEmpty(specDte.Text) && specDte.Text.Trim() != "")
                {
                    string specDt = (specDte as ExcelRange).Value.ToString();
                    double date = double.Parse(specDt);
                    data.specimenDate = DateTime.FromOADate(date).Date;
                }
                result.Add(data);
            }
            return result;
        }
    }
}
