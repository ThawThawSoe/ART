using OpenMRSLite.Helpers;
using OpenMRSLite.Helpers.PSI;
using OpenMRSLite.Models.OpenMRS;
using Org.BouncyCastle.Asn1.X509;
using SQLite;
using Syncfusion.Windows.Tools.Controls;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Data;

namespace OpenMRSLite.Models.Local
{
    [Table("Patients")]
    public class PatientModel
    {
        [PrimaryKey, AutoIncrement]
        public int? PatientId { get; set; }
        public bool is_shorterm_patient { get; set; }

        // No Uuid here on purpose. The hub identifies a patient by ART number -
        // one programme number is one patient record, wherever they attend - so a
        // per-installation UUID would have been a second key with no destination.
        // Visits keep theirs: a visit belongs to the facility that recorded it.

        // When this row last changed, for incremental sync. Maintained by database
        // triggers (LocalDb.EnsureChangeStamps) rather than by the code that saves,
        // so every write path stamps it - including raw SQL that never builds a
        // model object. Nullable only so a pre-v5 row can be told apart from a
        // stamped one before the seed runs.
        [Indexed(Name = "IX_Patients_LastUpdated", Order = 1)]
        public DateTime? LastUpdated { get; set; }
        public string SiteName { get; set; }
        public string ServiceDeliveryPoint { get; set; }
        public string ServiceDeliveryTowhship { get; set; }

        #region person Information
        public string Name { get; set; }
        public string NRCNumber { get; set; }
        public DateTime DOB { get; set; } = DateTime.Now;
        public int Gender { get; set; }
        public int Disability { get; set; }
        public int InternallyDisplaced { get; set; }
        public string PatientPhoneNo { get; set; }
        public string Address { get; set; }
        public string Township { get; set; }
        
        public string Region { get; set; }

        public string LocalTownshipName { get; set; }

        public string LocalRegionName { get; set; }
        #endregion

        #region supporter information

        public string SupporterName { get; set; }
        public string SupporterAddress { get; set; }
        public string SupporterPhoneNo { get; set; }
        #endregion

        #region ART_ID And Other Id
        public string ArtId { get; set; }
        public string BlackBookId { get; set; }
        public string Mpi { get; set; }

        public string IngoId { get; set; }
        public string IngoName { get; set; }
        public string HepCTreatRegNo { get; set; }
        #endregion

        #region hiv test data
        public DateTime? HIVTestDt { get; set; }
        public string HIVTestPlace { get; set; }

        #endregion

        #region enrollment data
        public int EnrollmentStatus { get; set; }
        public string EnrollmentOther { get; set; }
        public int EntryPoint { get; set; }

        public string EntryPointOther { get; set; }
        public string NameOfPrevClinic { get; set; }
        public DateTime? TransferInDt { get; set; }

        public int TransferInType { get; set; }

       
        #endregion

        #region Family History
        public int MaritalStatus { get; set; }
        [Ignore]
        public List<FamilyHistoryModel> FamilyMembers { get; set; }
        #endregion

        #region Personal History
        public int RiskFactor { get; set; }
        public string RiskFactorOther { get; set; }
        public int RiskFactor2 { get; set; }
        public bool SubTherapy { get; set; }
        public string TypeOfSub { get; set; }
        public string OSTOther { get; set; }
        public DateTime? SubStartDt { get; set; }
        public DateTime? SubStopDt { get; set; }
        public bool Literate { get; set; }

        public bool Employed { get; set; }
        public int Alcoholism { get; set; }
        public int MonthlyIncome { get; set; }

        #endregion


        #region ART Information
        public DateTime? ArtStartDt { get; set; }
        public string ArtStartRegimen { get; set; }
        public int CurrentArtLine { get; set; }
        public string CurrentArtRegimen { get; set; } //no need

        public DateTime? LastChangedArtDt { get; set; } // no need
        public int LastChangedType { get; set; } // no need
        public int LastChangedReason { get; set; } // no need
        public bool ArtBefore { get; set; }
        public int ArtHistoryType { get; set; }
        [Ignore]
        public List<ArtHistoryModel> ARTHistories { get; set; } = new List<ArtHistoryModel>();
        #endregion

        #region Outcome
        public int CurrentStatus { get; set; }
        public string NewClinic { get; set; }
        [Ignore]
        public List<OutcomeModel> Outcomes { get; set; }
        [Ignore]
        public DateTime LastVisitDate { get; set; }

        public int TransferOutType { get; set; }

        #endregion

        #region Lab Results
        public int? BaselineCd4Result { get; set; }
        public DateTime? BaselineCd4Dt { get; set; }
        public int? BaselineVlResult { get; set; }
        public DateTime? BaselineVlDt { get; set; }
        public int? RecentCd4Result { get; set; }
        public DateTime? RecentCd4Dt { get; set; }
        public int? RecentVlResult { get; set; }
        public DateTime? RecentVlDt { get; set; }

        //public int AderenceRating { get; set; }
        //public int InTimeRating { get; set; }

        //public bool PaperTransfer { get; set; }
        #endregion

        #region Visits
        [Ignore]
        public List<VisitModel> Visits { get; set; }

        [Ignore]
        public string LatestVisitRegimen { get; set; } = string.Empty;
        #endregion      


        #region creator and changed_by
        public int creator { get; set; }
        public DateTime date_created { get; set; }
        public int? changed_by { get; set; }
        public DateTime? date_changed { get; set; }

        #endregion

        public string Age
        {
            get
            {
                    if (DOB > DateTime.Today)
                        return "0 mth";

                    int years = DateTime.Today.Year - DOB.Year;
                    int months = DateTime.Today.Month - DOB.Month;

                    // Adjust if the birth month hasn't occurred yet in the current year
                    if (DateTime.Today.Day < DOB.Day)
                    {
                        months--;
                    }

                    if (months < 0)
                    {
                        years--;
                        months += 12;
                    }

                    // --- Formatting Logic ---
                    // If they are less than 1 year old, show months
                    if (years < 1)
                    {
                        // Handle edge case where child is less than a month old
                        return months == 0 ? "0 mth" : $"{months} mth";
                    }
                    else
                    {
                        // If they are 1 year or older, return just the years (as requested by typical medical records)
                        return $"{years} yrs";
                    }
            }
        }
        public PatientModel()
        {

        }
        public PatientModel(V2.PatientModel old)
        {
            ArtId = old.NapID;
            Mpi = old.MPI;
            IngoId = old.IngoID;
            IngoName = old.IngoName;

            Name = old.Name;
            DOB = DateTime.Parse(old.DOB);
            Gender = old.Sex;
            PatientPhoneNo = old.PatientPhoneNo;
            Address = old.Address;
            Township = old.Township;
            Region = old.Region;
            SupporterName = old.SupporterName;
            SupporterAddress = old.SupporterAddress;
            SupporterPhoneNo = old.SupporterPhoneNo;
            HIVTestDt = null;
            if (old.HIVTestDt != null)
                HIVTestDt = DateTime.Parse(old.HIVTestDt);

            HIVTestPlace = old.HIVTestPlace;
            EnrollmentStatus = old.EnrollmentStatus;
            EnrollmentOther = old.EnrollmentOther;
            EntryPoint = old.EntryPoint;
            EntryPointOther = old.EntryPointOther;
            NameOfPrevClinic = old.NameOfPrevClinic;
            
            TransferInDt = null;
            if (old.TransferInDt != null)
                TransferInDt = DateTime.Parse(old.TransferInDt);

            switch(old.RiskFactor)
            {
                case 2:
                    RiskFactor = 1;
                    break;
                case 3:
                    RiskFactor = 1 << 2;
                    break;
                case 4:
                    RiskFactor = 1 << 3;
                    break;
                case 1:
                case 5:
                case 6:
                case 7:
                    RiskFactor = 1 << 4;
                    break;
                default:
                    RiskFactor = 0;
                    break;
            }
            SubTherapy = old.SubTherapy;
            TypeOfSub = old.TypeOfSub;

            SubStartDt = null;
            if (old.SubStartDt != null)
                SubStartDt = DateTime.Parse(old.SubStartDt);

            SubStopDt = null;
            if (old.SubStopDt != null)
                SubStopDt = DateTime.Parse(old.SubStopDt);

            Literate = old.Literate;
            Employed = old.Employed;
            var alco = 0;
            if (int.TryParse(old.Alcoholism, out alco))
                System.Diagnostics.Debug.WriteLine("Error to convert alcoholism for patient ID: " + old.NapID);
            Alcoholism = alco;
            MonthlyIncome = old.MonthlyIncome;

            MaritalStatus = old.MaritalStatus;
            ArtBefore = old.ARTBefore;
        }

        public PatientModel(PatientDetailModel pt)
        {
            ArtId = pt.art_id;
            BlackBookId = pt.pre_art_id;
            Mpi = pt.mpi;
            IngoId = pt.ingo_id;
            IngoName = pt.ingo_name!=null? Convert.ToString(GlobalVars.IngoDict[pt.ingo_name]) :null;
            Name = pt.name;
            DOB = pt.dob;
            Gender = pt.gender == "M" ? 1 : 2;
            PatientPhoneNo = pt.phone;
            Address = pt.address;
            Region = pt.region;
            Township = pt.township;
            SupporterName = pt.supporter_name;
            SupporterPhoneNo = pt.supporter_ph;
            SupporterAddress = pt.supporter_address;
            
            if (pt.marital_status != null && GlobalVars.RevMaritalDict.ContainsKey(pt.marital_status))
                MaritalStatus = GlobalVars.RevMaritalDict[pt.marital_status];
            Literate = pt.literate == "Yes" ? true : false;
            Employed = pt.employed == "Yes" ? true : false;
            
            if (pt.alcoholism != null && GlobalVars.RevAlcoholism.ContainsKey(pt.alcoholism))
                Alcoholism = GlobalVars.RevAlcoholism[pt.alcoholism];
            
            if (pt.monthly_income != null && pt.monthly_income.Length > 0)
                MonthlyIncome = int.Parse(pt.monthly_income);
            
            HIVTestDt = pt.hiv_test_date;
            HIVTestPlace = pt.hiv_test_place;

            if (pt.enrollment_status != null && GlobalVars.RevEnrollmentDict.ContainsKey(pt.enrollment_status))
                EnrollmentStatus = GlobalVars.RevEnrollmentDict[pt.enrollment_status];
            
            if (pt.entry_point != null && GlobalVars.RevEntryPointsDict.ContainsKey(pt.entry_point))
                EntryPoint = GlobalVars.RevEntryPointsDict[pt.entry_point];
            
            TransferInDt = pt.transfer_in_date;
            NameOfPrevClinic = pt.prev_clinic_name;
            
            if (pt.risk_factor != null && GlobalVars.RevRiskFactorDict.ContainsKey(pt.risk_factor))
                RiskFactor = GlobalVars.RevRiskFactorDict[pt.risk_factor];
            
            if (pt.secondary_risk_factor != null && GlobalVars.RevRiskFactorDict.ContainsKey(pt.secondary_risk_factor))
                RiskFactor2 = GlobalVars.RevRiskFactorDict[pt.secondary_risk_factor];
            
            SubTherapy = pt.sub_therapy == "Yes" ? true : false;
            TypeOfSub = pt.sub_type;
            SubStartDt = pt.sub_start_date;
            SubStopDt = pt.sub_stop_date;
            
            ArtBefore = pt.art_before == "Yes" ? true : false;
            if (ArtBefore && pt.art_received_type != null && GlobalVars.RevPrevArtTypeDict.ContainsKey(pt.art_received_type))
            {
                ArtHistoryType = GlobalVars.RevPrevArtTypeDict[pt.art_received_type];
            }

            ArtStartDt = pt.art_start_date;
            ArtStartRegimen = pt.initial_regimen;
            CurrentArtRegimen = pt.current_regimen;
            CurrentArtLine = 1;
            if (pt.current_regimen_type != null)
            {
                if (pt.current_regimen_type.Contains("Second"))
                    CurrentArtLine = 2;
                else if (pt.current_regimen_type.Contains("Third"))
                    CurrentArtLine = 3;
            }

            LastChangedArtDt = pt.last_regimen_change_date;
            if (pt.last_regimen_change_reason != null)
            {
                if (GlobalVars.RevArtSubReasonDict.ContainsKey(pt.last_regimen_change_reason))
                {
                    LastChangedReason = GlobalVars.RevArtSubReasonDict[pt.last_regimen_change_reason];
                    LastChangedType = GlobalVars.ART_SUB;
                }                    
                else if (GlobalVars.RevArtSwitchReasonDict.ContainsKey(pt.last_regimen_change_reason))
                {
                    LastChangedReason = GlobalVars.RevArtSwitchReasonDict[pt.last_regimen_change_reason];
                    LastChangedType = GlobalVars.ART_SWITCH;
                }
                else if (GlobalVars.RevArtStopReasonDict.ContainsKey(pt.last_regimen_change_reason))
                {
                    LastChangedReason = GlobalVars.RevArtStopReasonDict[pt.last_regimen_change_reason];
                    LastChangedType = GlobalVars.ART_STOP;
                }
            }
        }

        public PatientModel(PsiPatientModel pt)
        {
            ArtId = pt.NapId;
            //PatientId = pt.patientid; // tempo stored
            IngoId = pt.psiPatientId;
            Name = pt.patientname;
            if (pt.age > 0) DOB = DateTime.Now.AddYears(pt.age * -1);
            Gender = pt.sex == "Male" ? 1 : 2;
            PatientPhoneNo = pt.phone;
            Address = pt.address;
            if (pt.riskfactor != null && GlobalVars.PsiRiskFactorDict.ContainsKey(pt.riskfactor))
                RiskFactor = GlobalVars.PsiRiskFactorDict[pt.riskfactor];

            NameOfPrevClinic = pt.ArtClinicName;
            HIVTestDt = pt.HivTestDt;
            ArtBefore = pt.ArtIn;
            ArtStartDt = pt.ArtInitDt;
            if (pt.ArtIn)
            {
                EntryPoint = GlobalVars.ART_TIN;
                ArtHistoryType = GlobalVars.EARLIER_LIFE_LONG_ART;
            }
            else if (pt.PreArtIn)
            {
                EntryPoint = GlobalVars.PRE_ART_TIN;
            }

            if (!string.IsNullOrEmpty(pt.initialRegimen))
            {
                if (ARTRegimenHelper.PsiArtCommentMap.ContainsKey(pt.initialRegimen))
                {
                    ArtStartRegimen = ARTRegimenHelper.PsiArtCommentMap[pt.initialRegimen];
                }
                else if (ARTRegimenHelper.PsiArtCommentMap.ContainsKey(GlobalVars.TLE))
                {
                    ArtStartRegimen = ARTRegimenHelper.PsiArtCommentMap[GlobalVars.TLE];
                }
            }            
        }

        /// <summary>
        /// Updates CurrentStatus from the outcome table after visits or outcomes change.
        /// The latest outcome (by reported date) is the current status when it was reported
        /// on or after the latest visit date. If the patient came back (a visit after it),
        /// an outcome status (Died / LFU / Transferred out) is cleared to Unknown; deleting
        /// that return visit makes the outcome current again. Ongoing / Missing / Due for LFU
        /// are not stored here: they are calculated from the latest visit.
        /// Outcome rows are never changed. Returns true when CurrentStatus changed.
        /// </summary>
        public bool ApplyOutcomeStatus(IEnumerable<VisitModel> visits, IEnumerable<OutcomeModel> outcomes)
        {
            var before = CurrentStatus;
            var latestVisit = visits == null ? null : visits.Where(v => v != null)
                .Select(v => (DateTime?)v.VisitDt.Date).DefaultIfEmpty(null).Max();
            var lastOutcome = outcomes == null ? null : outcomes
                .Where(o => o != null && (o.OutcomeReportDt ?? o.OutcomeDt).HasValue)
                .OrderBy(o => (o.OutcomeReportDt ?? o.OutcomeDt).Value)
                .ThenBy(o => o.OutcomeId ?? int.MaxValue)
                .LastOrDefault();

            if (lastOutcome != null
                && (latestVisit == null || (lastOutcome.OutcomeReportDt ?? lastOutcome.OutcomeDt).Value.Date >= latestVisit.Value))
                CurrentStatus = lastOutcome.OutcomeType;
            else if (CurrentStatus == GlobalVars.STATUS_DEATH || CurrentStatus == GlobalVars.STATUS_LFU
                     || CurrentStatus == GlobalVars.STATUS_TOUT)
                CurrentStatus = GlobalVars.STATUS_UNKNOWN;
            return CurrentStatus != before;
        }

        public string CheckStatus(VisitModel lastVisit, OutcomeModel lastOutcome, DateTime lastDay)
        {
            int CurrentStatus = 0;
            if (lastOutcome != null)
            {
                if (lastOutcome.OutcomeDt.HasValue
                    && lastOutcome.OutcomeDt.Value.Date >= lastVisit.VisitDt.Date)
                {
                    CurrentStatus = lastOutcome.OutcomeType;
                }
                else if (lastOutcome.OutcomeDt != null && lastOutcome.OutcomeDt < lastVisit.VisitDt)
                {
                    if (lastVisit.NextVisitDt >= lastDay)
                        CurrentStatus = GlobalVars.STATUS_REGULAR;
                    else if (lastVisit.NextVisitDt.AddDays(GlobalVars.LFU_COUNT) > lastDay)
                        CurrentStatus = GlobalVars.STATUS_MISSING;
                    else if (lastVisit.NextVisitDt.AddDays(GlobalVars.LFU_COUNT) <= lastDay)
                    {
                        CurrentStatus = GlobalVars.STATUS_LFU;
                    }
                }
            }
            else
            {
                if (lastVisit.NextVisitDt >= lastDay)
                    CurrentStatus = GlobalVars.STATUS_REGULAR;
                else if (lastVisit.NextVisitDt.AddDays(GlobalVars.LFU_COUNT) > lastDay)
                    CurrentStatus = GlobalVars.STATUS_MISSING;
                else if (lastVisit.NextVisitDt.AddDays(GlobalVars.LFU_COUNT) <= lastDay)
                {
                    CurrentStatus = GlobalVars.STATUS_LFU;
                    var lfuDt = lastVisit.NextVisitDt.AddDays(GlobalVars.LFU_COUNT);
                }
            }

            string status = string.Empty;
            switch (CurrentStatus)
            {
                case GlobalVars.STATUS_UNKNOWN:
                    status = "Unknown";
                    break;
                case GlobalVars.STATUS_REGULAR:
                    status = "Ongoing";
                    break;
                case GlobalVars.STATUS_MISSING:
                    status = "Missing";
                    break;
                case GlobalVars.STATUS_LFU:
                    status = "Loss to follow-up";
                    break;
                case GlobalVars.STATUS_TOUT:
                    status = "Transferred out";
                    break;
                case GlobalVars.STATUS_DEATH:
                    status = "Died";
                    break;
            }
            return status;
        }

        
    }
}
