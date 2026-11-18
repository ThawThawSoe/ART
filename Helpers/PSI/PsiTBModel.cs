using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenMRSLite.Helpers.PSI
{
    public class PsiTBModel
    {
        public int patientid { get; set; }
        public string psiPatientId { get; set; }
        public DateTime tbStartDate { get; set; }
        public string tbCode { get; set; }
        public string tbDescription { get; set; }
        public DateTime? tbOutcomeDt { get; set; }
        public string tbOUtcomeStatus { get; set; }
        public PsiTBModel() { }
        public static List<PsiTBModel> ToList(ExcelWorksheet ws)
        {
            List<PsiTBModel> result = new List<PsiTBModel>();
            var rowCount = ws.Dimension.End.Row;

            for (int i = 2; i <= rowCount; i++)
            {
                var data = new PsiTBModel();
                if (ws.Cells[i, 1].Text == "") break;
                //data.patientid = Convert.ToInt32(ws.Cells[i, 1].Text);
                data.psiPatientId = ws.Cells[i, 1].Text;
                var dt = ws.Cells[i, 2];
                if (dt.Text != "")
                {
                    string tbDt = (dt as ExcelRange).Value.ToString();
                    double date = double.Parse(tbDt);
                    data.tbStartDate = DateTime.FromOADate(date).Date;
                }
                data.tbCode = ws.Cells[i, 3].Text;
                data.tbDescription = ws.Cells[i, 4].Text;
                var outcomeDt = ws.Cells[i, 5];
                if (outcomeDt.Text != "")
                {
                    string tbDt = (outcomeDt as ExcelRange).Value.ToString();
                    double date = double.Parse(tbDt);
                    data.tbOutcomeDt = DateTime.FromOADate(date).Date;
                }
                data.tbOUtcomeStatus = ws.Cells[i, 6].Text;
                result.Add(data);
            }
            return result;
        }
    }
}
