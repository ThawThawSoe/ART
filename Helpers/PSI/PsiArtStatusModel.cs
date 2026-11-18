using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenMRSLite.Helpers.PSI
{
    public class PsiArtStatusModel
    {
        public int patientid { get; set; }
        public string psiPatientId { get; set; }
        public DateTime statusDate { get; set; }
        public string status { get; set; }
        public string statusDetail { get; set; }
        public string note { get; set; }

        public PsiArtStatusModel() { }

        public static List<PsiArtStatusModel> ToList(ExcelWorksheet ws)
        {
            List<PsiArtStatusModel> result = new List<PsiArtStatusModel>();
            var rowCount = ws.Dimension.End.Row;

            for (int i = 2; i <= rowCount; i++)
            {
                var data = new PsiArtStatusModel();
                if (ws.Cells[i, 1].Text == "") break;
                data.psiPatientId = ws.Cells[i, 1].Text;

                var statusDt = ws.Cells[i, 2];
                if (statusDt.Text != "")
                {
                    string sDate = (statusDt as ExcelRange).Value.ToString();
                    double date = double.Parse(sDate);
                    data.statusDate = DateTime.FromOADate(date).Date;
                }
                data.status = ws.Cells[i, 3].Text;
                data.statusDetail = ws.Cells[i, 4].Text;
                data.note = ws.Cells[i, 5].Text;
                result.Add(data);
            }
            return result;
        }
    }
}
