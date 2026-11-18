using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenMRSLite.Helpers.NAP
{
    public class MonthToMonthCohortDataModel
    {
        private int _childMaleCount = 0;
        public int ChildMaleCount { get { return ChildMaleList.Count;  } set { _childMaleCount = value; } }

        private int _adultMaleCount = 0;
        public int AdultMaleCount { get { return AdultMaleList.Count; } set { _adultMaleCount = value; } }

        private int _childFemaleCount = 0;
        public int ChildFemaleCount { get { return ChildFemaleList.Count; } set { _childFemaleCount = value; } }

        private int _adultFemaleCount = 0;
        public int AdultFemaleCount { get { return AdultFemaleList.Count; } set { _adultFemaleCount = value; } }

        private int _total = 0;
        public int Total { get { return GetTotal(); } set { _total = value; } }

        public List<PatientInfoModel> ChildMaleList { get; set; } = new List<PatientInfoModel>();
        public List<PatientInfoModel> AdultMaleList { get; set; } = new List<PatientInfoModel>();
        public List<PatientInfoModel> ChildFemaleList { get; set; } = new List<PatientInfoModel>();
        public List<PatientInfoModel> AdultFemaleList { get; set; } = new List<PatientInfoModel>();

        public int GetTotal()
        {
            return ChildMaleCount + ChildFemaleCount + AdultMaleCount + AdultFemaleCount;
        }

    }
}
