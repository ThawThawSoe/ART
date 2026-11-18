using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenMRSLite.Helpers.NAP
{
    public class YearlyCohortDataModel
    {
		public Dictionary<String, MonthToMonthCohortDataModel> YearlyCount = new Dictionary<String, MonthToMonthCohortDataModel>();

		private Dictionary<int, string> MonthArr = new Dictionary<int, string> {
			{1,"January"},{2,"February"},{3,"March"},{4,"April"},{5,"May"},{6,"June"},
			{7,"July" },{8,"August"},{9,"September"},{10,"October"},{11,"November"},{12,"December"}
		};

		private int _adultMaleTotal = 0;
		public int AdultMaleTotal { get { return GetYearlyAdultMale(); } set { _adultMaleTotal = value; } }

		private int _adultFemaleTotal = 0;
		public int AdultFemaleTotal { get { return GetYearlyAdultFemale(); } set { _adultFemaleTotal = value; } }

		private int _childMaleTotal = 0;
		public int ChildMaleTotal { get { return GetYearlyChilMale(); } set { _childMaleTotal = value; } }

		private int _childFemaleTotal = 0;
		public int ChildFemaleTotal { get { return GetYearlyChildFemale(); } set { _childFemaleTotal = value; } }
		
		private int _yearlyTotal = 0;
		public int YearlyTotal { get { return GetYearlyTotal(); } set { _yearlyTotal = value; } }

		public YearlyCohortDataModel()
        {
			//YearlyCount.Add("January", new MonthToMonthCohortDataModel());
			//YearlyCount.Add("February", new MonthToMonthCohortDataModel());
			//YearlyCount.Add("March", new MonthToMonthCohortDataModel());
			//YearlyCount.Add("April", new MonthToMonthCohortDataModel());
			//YearlyCount.Add("May", new MonthToMonthCohortDataModel());
			//YearlyCount.Add("June", new MonthToMonthCohortDataModel());
			//YearlyCount.Add("July", new MonthToMonthCohortDataModel());
			//YearlyCount.Add("August", new MonthToMonthCohortDataModel());
			//YearlyCount.Add("September", new MonthToMonthCohortDataModel());
			//YearlyCount.Add("October", new MonthToMonthCohortDataModel());
			//YearlyCount.Add("November", new MonthToMonthCohortDataModel());
			//YearlyCount.Add("December", new MonthToMonthCohortDataModel());
			foreach (var mth in MonthArr)
				YearlyCount.Add(mth.Value, new MonthToMonthCohortDataModel());
		}
		public int GetYearlyAdultMale()
		{
			int total = 0;
			foreach(var mth in MonthArr)
            {
				total += YearlyCount[mth.Value].AdultMaleCount;
            }
			return total;
		}

		public int GetYearlyAdultFemale()
		{
			int total = 0;
			foreach (var mth in MonthArr)
			{
				total += YearlyCount[mth.Value].AdultFemaleCount;
			}
			return total;
		}

		public int GetYearlyChilMale()
		{
			int total = 0;
			foreach (var mth in MonthArr)
			{
				total += YearlyCount[mth.Value].ChildMaleCount;
			}
			return total;
		}

		public int GetYearlyChildFemale()
		{
			int total = 0;
			foreach (var mth in MonthArr)
			{
				total += YearlyCount[mth.Value].ChildFemaleCount;
			}
			return total;
		}

		public int GetYearlyTotal()
		{
			int total = 0;
			foreach (var mth in MonthArr)
			{
				total += YearlyCount[mth.Value].Total;
			}
			return total;
		}
	}

}
