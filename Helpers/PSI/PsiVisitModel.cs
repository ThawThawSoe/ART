using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenMRSLite.Helpers.PSI
{
    public class PsiVisitModel
    {
        public int patientid { get; set; }
        public string psiPatientId { get; set; }
        public DateTime lastVisitDate { get; set; }
        public DateTime? nextVisitDate { get; set; }
        public Decimal? weight { get; set; }
        public bool? oi { get; set; }
        public string oiStr { get; set; } = "FALSE";
        public bool? cpt { get; set; }
        public string cptStr { get; set; } = "FALSE";
        public string tbStatus { get; set; }
        public DateTime? tbDiagnosisDt { get; set; }
        public int? tptFirstVisitYr { get; set; }
        public string tptEvalution { get; set; }
        public bool? tptDecision { get; set; }
        public string tptReason { get; set; }
        public string tptOutcome { get; set; }
        public DateTime? tptOutcomeDt { get; set; }
        public string adherence { get; set; }
        public int? monthDispensing { get; set; }
        public string note { get; set; }
        public string who { get; set; }

        public static List<PsiVisitModel> ToList(ExcelWorksheet ws)
        {
            List<PsiVisitModel> result = new List<PsiVisitModel>();
            var rowCount = ws.Dimension.End.Row;

            for (int i = 2; i <= rowCount; i++)
            {
                var data = new PsiVisitModel();
                if (string.IsNullOrEmpty(ws.Cells[i, 1].Text)) break;
                data.psiPatientId = ws.Cells[i, 1].Text;

                var visitDt = ws.Cells[i, 2];
                if (!string.IsNullOrEmpty(visitDt.Text))
                {
                    string vDate = (visitDt as ExcelRange).Value.ToString();
                    double date = double.Parse(vDate);
                    data.lastVisitDate = DateTime.FromOADate(date).Date;
                }

                var appointmentDt = ws.Cells[i, 3];
                if (!string.IsNullOrEmpty(appointmentDt.Text))
                {
                    string appDate = (appointmentDt as ExcelRange).Value.ToString();
                    double date = double.Parse(appDate);
                    data.nextVisitDate = DateTime.FromOADate(date).Date;
                }

                var wg = ws.Cells[i, 4].Text;
                if(!string.IsNullOrEmpty(wg)) data.weight = Convert.ToDecimal(wg);

                data.oi = ws.Cells[i, 5].Text == "1" ? true : false;
                data.cpt = ws.Cells[i, 6].Text == "1" ? true : false;
                data.tbStatus = ws.Cells[i, 7].Text;

                var tbReferDt = ws.Cells[i, 8];
                if (!string.IsNullOrEmpty(tbReferDt.Text))
                {
                    string tbDate = (tbReferDt as ExcelRange).Value.ToString();
                    double date = double.Parse(tbDate);
                    data.tbDiagnosisDt = DateTime.FromOADate(date).Date;
                }

                var tptYr = ws.Cells[i, 9].Text;

                if(tptYr != "" && tptYr != null && !tptYr.Equals("No", StringComparison.OrdinalIgnoreCase))
                    data.tptFirstVisitYr = Convert.ToInt32(tptYr);

                data.tptEvalution = ws.Cells[i, 10].Text;
                data.tptDecision = ws.Cells[i, 11].Text == "1" ? true : false;
                data.tptReason = ws.Cells[i, 12].Text;
                data.tptOutcome = ws.Cells[i, 13].Text;

                /*var tptDt = ws.Cells[i, 14];
                if (!string.IsNullOrEmpty(tptDt.Text))
                {
                    string tptDate = (tptDt as ExcelRange).Value.ToString();
                    double date = double.Parse(tptDate);
                    data.tptOutcomeDt = DateTime.FromOADate(date).Date;
                }*/
                data.adherence = ws.Cells[i, 14].Text;
                var dispensing = ws.Cells[i, 15].Text;
                if (!string.IsNullOrEmpty(dispensing)) data.monthDispensing = Convert.ToInt32(dispensing);

                data.note = ws.Cells[i, 16].Text;
                data.who = ws.Cells[i, 17].Text;
                if (data.who == "#N/A") data.who = null;
                result.Add(data);
            }
            return result;
        }
    }
}
