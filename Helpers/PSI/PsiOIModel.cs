using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenMRSLite.Helpers.PSI
{
    public class PsiOIModel
    {
        public int patientid { get; set; }
        public string psiPatientId { get; set; }
        public DateTime oiDate { get; set; }
        public string oi { get; set; }
        public int? napId { get; set; }
        public PsiOIModel() { }

        public static List<PsiOIModel> ToList(ExcelWorksheet ws)
        {
            List<PsiOIModel> result = new List<PsiOIModel>();
            var rowCount = ws.Dimension.End.Row;

            for (int i = 2; i <= rowCount; i++)
            {
                var data = new PsiOIModel();
                if (ws.Cells[i, 1].Text == "") break;
                //data.patientid = Convert.ToInt32(ws.Cells[i, 1].Text);
                data.psiPatientId = ws.Cells[i, 1].Text;

                var dt = ws.Cells[i, 2];
                if (dt.Text != "")
                {
                    string oiDt = (dt as ExcelRange).Value.ToString();
                    double date = double.Parse(oiDt);
                    data.oiDate = DateTime.FromOADate(date).Date;
                }
                data.oi = ws.Cells[i, 3].Text;
                data.napId = Convert.ToInt32(ws.Cells[i, 4].Text);
                result.Add(data);
            }
            return result;
        }
    }
}
