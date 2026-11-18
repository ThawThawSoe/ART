using OpenMRSLite.DAL;
using OpenMRSLite.Models.Local;
using System.Collections.Generic;
using System.Linq;

namespace OpenMRSLite.Helpers
{
    public class AttendanceGraphModel
    {
        public string DateAxis { get; set; }
        public int PatientCountAxis { get; set; }
    }

    public class DashboardHelper
    {
        public DashboardHelper()
        {

        }

        public List<AttendanceGraphModel> GetAttendance()
        {
            var data = LocalDb.Instance.db.Table<VisitModel>().GroupBy(x => x.VisitDt).Select(x => new AttendanceGraphModel { DateAxis = x.Key.ToString("dd-MMM"), PatientCountAxis = x.Count() }).ToList();
            foreach(var d in data)
            {
                System.Diagnostics.Debug.WriteLine(d.DateAxis + " | " + d.PatientCountAxis);
            }
            return data;
        }
    }
}
