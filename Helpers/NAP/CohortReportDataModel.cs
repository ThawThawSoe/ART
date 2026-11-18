using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenMRSLite.Helpers.NAP
{
    public class CohortReportDataModel
    {
        public YearlyCohortDataModel NewArt { get; set; } = new YearlyCohortDataModel();
        public YearlyCohortDataModel TransferIn { get; set; } = new YearlyCohortDataModel();
        public YearlyCohortDataModel TransferOut { get; set; } = new YearlyCohortDataModel();
        public YearlyCohortDataModel Expired { get; set; } = new YearlyCohortDataModel();
        public YearlyCohortDataModel Lfu { get; set; } = new YearlyCohortDataModel();
        public YearlyCohortDataModel StopArt { get; set; } = new YearlyCohortDataModel();
        public YearlyCohortDataModel StillOnTx { get; set; } = new YearlyCohortDataModel();
        public YearlyCohortDataModel Unknown { get; set; } = new YearlyCohortDataModel();
        public YearlyCohortDataModel VlTest { get; set; } = new YearlyCohortDataModel();
        public YearlyCohortDataModel VlResult { get; set; } = new YearlyCohortDataModel();
        public List<PatientInfoModel> AllPatients { get; set; } = new List<PatientInfoModel>();
        public string ReportingYear { get; set; }

        public const int Type_New = 1;
        public const int Type_Tin = 2;
        public const int Type_Tout = 3;
        public const int Type_OnTx = 4;
        public const int Type_Vl = 41;
        public const int Type_Vl_1000 = 42;
        public const int Type_Expired = 5;
        public const int Type_Lfu = 6;
        public const int Type_Stop = 7;
        public const int Type_Unknown = 8;

        const int MALE = 1;
        const int FEMALE = 2;
        public void GroupType(string month, PatientInfoModel pt, int Type)
        {
            switch (Type)
            {
                case Type_New:
                    if (pt.Gender == MALE)
                    {
                        if (pt.Age >= 15)
                           NewArt.YearlyCount[month].AdultMaleList.Add(pt);
                        else NewArt.YearlyCount[month].ChildMaleList.Add(pt);
                    }
                    else
                    {
                        if (pt.Age >= 15)
                            NewArt.YearlyCount[month].AdultFemaleList.Add(pt);
                        else NewArt.YearlyCount[month].ChildFemaleList.Add(pt);
                    }
                    break;
                case Type_Tin:
                    if (pt.Gender == MALE)
                    {
                        if (pt.Age >= 15)
                            TransferIn.YearlyCount[month].AdultMaleList.Add(pt);
                        else TransferIn.YearlyCount[month].ChildMaleList.Add(pt);
                    }
                    else
                    {
                        if (pt.Age >= 15)
                            TransferIn.YearlyCount[month].AdultFemaleList.Add(pt);
                        else TransferIn.YearlyCount[month].ChildFemaleList.Add(pt);
                    }
                    break;
                case Type_Tout:
                    if (pt.Gender == MALE)
                    {
                        if (pt.Age >= 15)
                            TransferOut.YearlyCount[month].AdultMaleList.Add(pt);
                        else TransferOut.YearlyCount[month].ChildMaleList.Add(pt);
                    }
                    else
                    {
                        if (pt.Age >= 15)
                            TransferOut.YearlyCount[month].AdultFemaleList.Add(pt);
                        else TransferOut.YearlyCount[month].ChildFemaleList.Add(pt);
                    }
                    break;
                case Type_OnTx:
                    if (pt.Gender == MALE)
                    {
                        if (pt.Age >= 15)
                            StillOnTx.YearlyCount[month].AdultMaleList.Add(pt);
                        else StillOnTx.YearlyCount[month].ChildMaleList.Add(pt);
                    }
                    else
                    {
                        if (pt.Age >= 15)
                            StillOnTx.YearlyCount[month].AdultFemaleList.Add(pt);
                        else StillOnTx.YearlyCount[month].ChildFemaleList.Add(pt);
                    }
                    break;
                case Type_Vl:
                    if (pt.Gender == MALE)
                    {
                        if (pt.Age >= 15)
                            VlTest.YearlyCount[month].AdultMaleList.Add(pt);
                        else VlTest.YearlyCount[month].ChildMaleList.Add(pt);
                    }
                    else
                    {
                        if (pt.Age >= 15)
                            VlTest.YearlyCount[month].AdultFemaleList.Add(pt);
                        else VlTest.YearlyCount[month].ChildFemaleList.Add(pt);
                    }
                    break;
                case Type_Vl_1000:
                    if (pt.Gender == MALE)
                    {
                        if (pt.Age >= 15)
                            VlResult.YearlyCount[month].AdultMaleList.Add(pt);
                        else VlResult.YearlyCount[month].ChildMaleList.Add(pt);
                    }
                    else
                    {
                        if (pt.Age >= 15)
                            VlResult.YearlyCount[month].AdultFemaleList.Add(pt);
                        else VlResult.YearlyCount[month].ChildFemaleList.Add(pt);
                    }
                    break;
                case Type_Expired:
                    if (pt.Gender == MALE)
                    {
                        if (pt.Age >= 15)
                            Expired.YearlyCount[month].AdultMaleList.Add(pt);
                        else Expired.YearlyCount[month].ChildMaleList.Add(pt);
                    }
                    else
                    {
                        if (pt.Age >= 15)
                            Expired.YearlyCount[month].AdultFemaleList.Add(pt);
                        else Expired.YearlyCount[month].ChildFemaleList.Add(pt);
                    }
                    break;
                case Type_Lfu:
                    if (pt.Gender == MALE)
                    {
                        if (pt.Age >= 15)
                            Lfu.YearlyCount[month].AdultMaleList.Add(pt);
                        else Lfu.YearlyCount[month].ChildMaleList.Add(pt);
                    }
                    else
                    {
                        if (pt.Age >= 15)
                            Lfu.YearlyCount[month].AdultFemaleList.Add(pt);
                        else Lfu.YearlyCount[month].ChildFemaleList.Add(pt);
                    }
                    break;
                case Type_Stop:
                    if (pt.Gender == MALE)
                    {
                        if (pt.Age >= 15)
                            StopArt.YearlyCount[month].AdultMaleList.Add(pt);
                        else StopArt.YearlyCount[month].ChildMaleList.Add(pt);
                    }
                    else
                    {
                        if (pt.Age >= 15)
                            StopArt.YearlyCount[month].AdultFemaleList.Add(pt);
                        else StopArt.YearlyCount[month].ChildFemaleList.Add(pt);
                    }
                    break;
                case Type_Unknown:
                    if (pt.Gender == MALE)
                    {
                        if (pt.Age >= 15)
                            Unknown.YearlyCount[month].AdultMaleList.Add(pt);
                        else Unknown.YearlyCount[month].ChildMaleList.Add(pt);
                    }
                    else
                    {
                        if (pt.Age >= 15)
                            Unknown.YearlyCount[month].AdultFemaleList.Add(pt);
                        else Unknown.YearlyCount[month].ChildFemaleList.Add(pt);
                    }
                    break;
            }
        }
        public void GetReportData(List<PatientInfoModel> _patients, DateTime lastDate, string month)
        {
            foreach (var pt in _patients)
            {
                pt.Reporting_Month = month;
                // for age calculation depand on reporting month
                pt.ReportingLastDay = lastDate;
                // Transfer in
                if (pt.ArtBefore && pt.ArtHistoryType == GlobalVars.EARLIER_LIFE_LONG_ART && pt.TransferInDt.HasValue)
                {
                    pt.Enrollment = GlobalVars.TRANSFER_IN;
                    GroupType(month, pt, Type_Tin);
                }
                // New
                else
                {
                    pt.Enrollment = GlobalVars.NEW;
                    GroupType(month, pt, Type_New);
                }
                
                // Outcome
                if (pt.OutcomeType == GlobalVars.EOF_Death)
                {
                    pt.Latest_Status = GlobalVars.EXPIRED;
                    GroupType(month, pt, Type_Expired);
                }
                else if (pt.OutcomeType == GlobalVars.EOF_TransferOut
                    && pt.OutcomeReportDt.Value.Date >= pt.LastVisitDt.Value.Date)
                {
                    pt.Latest_Status = GlobalVars.TRANSFER_OUT;
                    GroupType(month, pt, Type_Tout);
                }
                else if (pt.ArtChangeType == GlobalVars.ART_STOP)
                {
                    pt.Latest_Status = GlobalVars.STOPPED;
                    pt.ArtStoppedDt = pt.LastVisitDt; // need to check actual stop date or not
                    GroupType(month, pt, Type_Stop);
                }
                else if (pt.OutcomeType == GlobalVars.EOF_LFU
                    && pt.OutcomeReportDt.Value.Date >= pt.LastVisitDt.Value.Date)
                {
                    pt.Latest_Status = GlobalVars.LFU;
                    GroupType(month, pt, Type_Lfu);
                }
                else if (pt.NextVisitDt.HasValue)
                {
                    pt.LfuDt = pt.NextVisitDt.Value.AddDays(GlobalVars.LFU_COUNT);
                    if (pt.LfuDt <= lastDate)
                    {
                        pt.Latest_Status = GlobalVars.LFU;
                        GroupType(month, pt, Type_Lfu);
                    }
                    else
                    {
                        pt.Latest_Status = GlobalVars.STILL_ON_TREATMENT;
                        GroupType(month, pt, Type_OnTx);
                        // vl result
                        if (pt.VL.HasValue)
                        {
                            GroupType(month, pt, Type_Vl);
                            if (pt.VL < 1000)
                                GroupType(month, pt, Type_Vl_1000);
                        }
                    }
                }
                else 
                {
                    pt.Latest_Status = GlobalVars.UNKNOWN;
                    GroupType(month, pt, Type_Unknown);
                }

                AllPatients.Add(pt);
            }
        }
    }
}
