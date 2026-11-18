using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenMRSLite.Helpers.PSI
{
    public class PsiClientStatusModel
    {
        public int patientid { get; set; }
        public string psiPatientId { get; set; }
        public DateTime statusDate { get; set; }
        public string clientStatus { get; set; }

        public PsiClientStatusModel() { }

        public static List<PsiClientStatusModel> ToList(ExcelWorksheet ws)
        {
            List<PsiClientStatusModel> result = new List<PsiClientStatusModel>();
            var rowCount = ws.Dimension.End.Row;

            for (int i = 2; i <= rowCount; i++)
            {
                var data = new PsiClientStatusModel();
                if (ws.Cells[i, 1].Text == "") break;
                //data.patientid = Convert.ToInt32(ws.Cells[i, 1].Text);
                data.psiPatientId = ws.Cells[i, 1].Text;

                var statusDt = ws.Cells[i, 2];
                if (statusDt.Text != "")
                {
                    string sDate = (statusDt as ExcelRange).Value.ToString();
                    double date = double.Parse(sDate);
                    data.statusDate = DateTime.FromOADate(date).Date;
                }
                data.clientStatus = ws.Cells[i, 3].Text;
                result.Add(data);
            }
            return result;
        }
    }
}
