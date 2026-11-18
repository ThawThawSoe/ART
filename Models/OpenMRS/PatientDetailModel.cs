using OpenMRSLite.Helpers;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Windows;

namespace OpenMRSLite.Models.OpenMRS
{
    [Table("patient_detail")]
    public class PatientDetailModel
    {
        [Key]
        public int id { get; set; }
        public int patient_id { get; set; }
        //[ForeignKey("patient_id")]

        public string pre_art_id { get; set; }
        public string art_id { get; set; }
        public string mpi { get; set; }
        public string ingo_id { get; set; }
        public string ingo_name { get; set; }
        public string name { get; set; }
        public DateTime dob { get; set; }
        public string place_of_birth { get; set; }
        public string gender { get; set; }
        public string phone { get; set; }
        public string address { get; set; }
        public string region { get; set; }
        public string township { get; set; }
        public string city_village { get; set; }
        public string supporter_name { get; set; }
        public string supporter_ph { get; set; }
        public string supporter_address { get; set; }
        public string marital_status { get; set; }
        public string literate { get; set; }
        public string employed { get; set; }
        public string alcoholism { get; set; }
        public string monthly_income { get; set; }
        public DateTime? hiv_test_date { get; set; }
        public string hiv_test_place{ get; set; }
        public string enrollment_status { get; set; }
        public DateTime? enroll_date { get; set; }
        public string entry_point { get; set; }
        public DateTime? transfer_in_date { get; set; }
        public string prev_clinic_name { get; set; }
        public string risk_factor { get; set; }
        public string secondary_risk_factor { get; set; }
        public string sub_therapy { get; set; }
        public string sub_type { get; set; }
        public DateTime? sub_start_date { get; set; }
        public DateTime? sub_stop_date { get; set; }
        public string art_before { get; set; }
        public string art_received_type { get; set; }
        public string currently_received_art { get; set; }
        public DateTime? art_start_date { get; set; }
        public DateTime? art_continue_date { get; set; }
        public DateTime? art_stop_date { get; set; }
        public string art_stop_reason { get; set; }
        public string initial_regimen { get; set; }
        public string current_regimen { get; set; }
        public string current_regimen_type { get; set; }
        public string current_regimen_dose { get; set; }
        public DateTime? last_regimen_change_date { get; set; }
        public string last_regimen_change_reason { get; set; }
        public string current_status { get; set; }
        public DateTime? status_update_date { get; set; }
        public DateTime? date_created { get; set; }
        public DateTime? date_changed { get; set; }
        public string hcv_id { get; set; }
        public PatientDetailModel() { }
        public PatientDetailModel(Models.Local.PatientModel pt)
        {
            art_id = pt.ArtId;
            mpi = pt.Mpi;
            ingo_id = pt.IngoId;
            hcv_id = pt.HepCTreatRegNo;
            if (!string.IsNullOrEmpty(pt.IngoName))
            ingo_name = GlobalVars.RevIngoDict[int.Parse(pt.IngoName)];
            name = pt.Name;
            dob = pt.DOB;
            gender = pt.Gender == 1 ? "M" : "F";
            phone = pt.PatientPhoneNo;
            address = pt.Address;
            region = pt.Region;
            township = pt.Township;
            supporter_name = pt.SupporterName;
            supporter_ph = pt.SupporterPhoneNo;
            supporter_address = pt.SupporterAddress;
            if (pt.MaritalStatus > 0)
                marital_status = GlobalVars.MaritalDict[pt.MaritalStatus];
            literate = pt.Literate ? "Yes" : "No";
            employed = pt.Employed ? "Yes" : "No";
            if (pt.Alcoholism > 0)
                alcoholism = GlobalVars.Alcoholism[pt.Alcoholism];
            monthly_income = pt.MonthlyIncome.ToString();
            if (pt.HIVTestDt.HasValue)
                hiv_test_date = pt.HIVTestDt.Value.Date;
            hiv_test_place = pt.HIVTestPlace;
            if (pt.EnrollmentStatus > 0)
                enrollment_status = GlobalVars.EnrollmentDict[pt.EnrollmentStatus];

            // First visit date for enroll date

            if (pt.EntryPoint > 0)
                entry_point = GlobalVars.EntryPointsDict[pt.EntryPoint];
            transfer_in_date = pt.TransferInDt;
            prev_clinic_name = pt.NameOfPrevClinic;
            if (pt.RiskFactor > 0)
                risk_factor = GlobalVars.RiskFactorDict[pt.RiskFactor];

            if (pt.RiskFactor2 > 0)
                secondary_risk_factor = GlobalVars.RiskFactorDict[pt.RiskFactor2];
            sub_therapy = pt.SubTherapy ? "Yes" : "No";
            sub_type = pt.TypeOfSub;
            sub_start_date = pt.SubStartDt;
            sub_stop_date = pt.SubStopDt;

            art_before = pt.ArtBefore ? "Yes" : "No";
            if (pt.ArtHistoryType > 0)
                art_received_type = GlobalVars.PrevArtTypeDict[pt.ArtHistoryType];

            // Currently Received ART
            art_start_date = pt.ArtStartDt;
            // ART continue date
            // ART stop date
            // ART Stop reason

            initial_regimen = pt.ArtStartRegimen;
            current_regimen = pt.CurrentArtRegimen;

            // Current ART Line
            // Current Dose
            last_regimen_change_date = pt.LastChangedArtDt;
            if ((pt.LastChangedType == GlobalVars.ART_SUB || pt.LastChangedType == GlobalVars.ART_RESTART_SUB) && pt.LastChangedReason > 0)
                last_regimen_change_reason = GlobalVars.ArtSubReasonDict[pt.LastChangedReason];
            else if ((pt.LastChangedType == GlobalVars.ART_SWITCH || pt.LastChangedType == GlobalVars.ART_RESTART_SWITCH) && pt.LastChangedReason > 0)
                last_regimen_change_reason = GlobalVars.ArtSwitchReasonDict[pt.LastChangedReason];
            else if (pt.LastChangedType == GlobalVars.ART_STOP && pt.LastChangedReason > 0)
                last_regimen_change_reason = GlobalVars.ArtStopReasonDict[pt.LastChangedReason];


            switch (pt.CurrentStatus)
            {
                case GlobalVars.STATUS_UNKNOWN:
                    current_status = "Unknown";
                    break;
                case GlobalVars.STATUS_REGULAR:
                    current_status = "Ongoing";
                    break;
                case GlobalVars.STATUS_MISSING:
                    current_status = "Missing";
                    break;
                case GlobalVars.STATUS_LFU:
                    current_status = "Loss to follow-up";
                    break;
                case GlobalVars.STATUS_TOUT:
                    current_status = "Transferred out";
                    break;
                case GlobalVars.STATUS_DEATH:
                    current_status = "Died";
                    break;
            }

            status_update_date = DateTime.Now;
            date_created = DateTime.Now;
            date_changed = DateTime.Now;
        }
    }
}
