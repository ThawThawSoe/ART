using OfficeOpenXml;
using System;
using System.Collections.Generic;

namespace OpenMRSLite.Helpers.OpenMRS
{
    public class ViralLoadModel
    {
        public int patientId { get; set; }
        public string artId { get; set; }
        public string ingoId { get; set; }
        public DateTime visitDate { get; set; }
        public DateTime? collectionDate { get; set; }
        public DateTime resultDate { get; set; }
        public int results { get; set; }
        public string plateform { get; set; }
        public bool vlDetection { get; set; }

        public static List<ViralLoadModel> ToList(ExcelWorksheet ws)
        {
            List<ViralLoadModel> result = new List<ViralLoadModel>();
            var rowCount = ws.Dimension.End.Row;
            for (int i = 2; i <= rowCount; i++)
            {
                var data = new ViralLoadModel();
                if (ws.Cells[i, 1].Text == "") break;
                else data.artId = ws.Cells[i, 1].Text;

                var visitDt = ws.Cells[i, 2];
                Console.WriteLine("visit Date : "+visitDt);
                Console.WriteLine("visit TExt : " + visitDt.Text);
                if (visitDt.Text != "")
                {
                    data.visitDate = DateTimeHelper.ParseDateTime(visitDt.Text).Value;
                }

                var collectioonDt = ws.Cells[i, 3];
                if (collectioonDt.Text != "")
                {
                    data.collectionDate = DateTimeHelper.ParseDateTime(collectioonDt.Text).Value;
                }

                var resultDt = ws.Cells[i, 4];
                if (resultDt.Text != "")
                {
                    data.resultDate = DateTimeHelper.ParseDateTime(resultDt.Text).Value;
                }

                data.results = Convert.ToInt32(ws.Cells[i, 5].Value);
                data.plateform = ws.Cells[i, 6].Text;
                if(ws.Cells[i, 7].Text != "")
                    data.vlDetection = ws.Cells[i, 7].Text == "Undetected" ? true : false;
                result.Add(data);
            }
            return result;
        }
    }
}
