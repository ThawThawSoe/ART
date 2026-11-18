using OpenMRSLite.Models.Local;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenMRSLite.Helpers.NAP
{
    public class PatientInfoModel
    {
        public int PatientId { get; set; }
        public string Name { get; set; }
        public string ArtId { get; set; }
        public string IngoId { get; set; }
        public string IngoName { get; set; }
        public string SiteName { get; set; }
        public DateTime DOB { get; set; }
        public int Gender { get; set; }
        public DateTime? EnrollDt { get; set; }
        public DateTime? ArtStartDt { get; set; }
        public DateTime? LfuDt { get; set; }
        public DateTime? LastVisitDt { get; set; }
        public DateTime? NextVisitDt { get; set; }
        public string CurrentRegimen { get; set; }
        public string Dosage { get; set; }
        public int ArtChangeType { get; set; }
        public int ArtReason { get; set; }
        public string ArtOther { get; set; }
        public int ArtLine { get; set; } = 0;

        public string PrevCurrentRegimen { get; set; }
        public int PrevArtLine { get; set; }
        public DateTime? ArtSwitchDt { get; set; }

        // transfer or new patient
        public bool ArtBefore { get; set; }
        public int ArtHistoryType { get; set; }
        public DateTime? TransferInDt { get; set; }
        public int OutcomeType { get; set; } = 0;
        public DateTime? OutcomeDt { get; set; }
        public DateTime? OutcomeReportDt { get; set; }
        public bool IsArtStopped { get; set; }
        public DateTime? ArtStoppedDt { get; set; }
        public int VLCount { get; set; } = 0;
        public int? FirstVLOver1000 { get; set; }
        public DateTime? FirstVLOver1000Dt { get; set; }
        public int? ConseqVLOver1000 { get; set; }
        public DateTime? ConseqVLOver1000Dt { get; set; }

        public int? VL { get; set; }
        public DateTime? VLSampleCollectDt { get; set; }
        public DateTime? VLResultDt { get; set; }
        public DateTime ReportingLastDay { get; set; }
        public string Enrollment { get; set; }
        public string Latest_Status { get; set; }
        public string Reporting_Month { get; set; }
        public string Reporting_Year { get; set; }

        public string FirstOutcome { get; set; }
        public DateTime? FirstOutcomeDt { get; set; }
        public DateTime? FirstVisitByRptPeriod { get; set; }
        public DateTime? FirstNextVisitByRptPeriod { get; set; }
        public DateTime? SecondVisitByRptPeriod { get; set; }

        public int _age;
        public int Age
        {
            get
            {
                return GetAge(this.ReportingLastDay != null? this.ReportingLastDay : this.LastVisitDt.Value);
            }
            set
            {
                _age = value;
            }
        }
        public int GetAge(DateTime onDate)
        {
            if (this.DOB == null) return 0;

            DateTime today = DateTime.Today;
            if (onDate != null) today = onDate;

            int currentAge = today.Year - this.DOB.Year;
            int todaysMonth = today.Month;
            int bdayMonth = this.DOB.Month;

            int todaysDay = today.Day;
            int bdayDay = this.DOB.Day;
            if (todaysMonth < bdayMonth)
            {
                currentAge--;
            }
            else if (todaysMonth == bdayMonth && todaysDay < bdayDay)
            {
                currentAge--;
            }

            return currentAge;
        }
    }
}
