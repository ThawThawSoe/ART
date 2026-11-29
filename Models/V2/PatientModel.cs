using SQLite;
using System;
using System.Collections.Generic;

namespace OpenMRSLite.Models.V2
{
    [Table("Patients")]
    public class PatientModel : BaseModel
    {
        [PrimaryKey]
        public int PatientID { get; set; }
        public bool is_shorterm_patient { get; set; }

        #region Other IDs
        public string NapID { get; set; }
        public string MPI { get; set; }
        public string IngoID { get; set; }
        public string IngoName { get; set; }
        #endregion

        #region Patient Identification
        public string Name { get; set; }
        public string DOB { get; set; }
        public int Sex { get; set; }
        public int Disability { get; set; }
        public int InternallyDisplaced { get; set; }
        public string PatientPhoneNo { get; set; }
        public string Address { get; set; }
        public string Township { get; set; }
        public string LocalTownshipName { get; set; }
        public string Region { get; set; }
        public string SupporterName { get; set; }
        public string SupporterAddress { get; set; }
        public string SupporterPhoneNo { get; set; }
        public string HIVTestDt { get; set; }
        public string HIVTestPlace { get; set; }
        public int EnrollmentStatus { get; set; }
        public string EnrollmentOther { get; set; }
        public int EntryPoint { get; set; }
        public string EntryPointOther { get; set; }
        public string NameOfPrevClinic { get; set; }
        public string TransferInDt { get; set; }

        public int PrevClinicType { get; set; }
        #endregion

        #region Personal History
        public int RiskFactor { get; set; }
        public bool SubTherapy { get; set; }
        public string TypeOfSub { get; set; }
        public string SubStartDt { get; set; }
        public string SubStopDt { get; set; }
        public bool Literate { get; set; }
        public bool Employed { get; set; }
        public string Alcoholism { get; set; }
        public int MonthlyIncome { get; set; }
        #endregion

        #region Family History
        public int MaritalStatus { get; set; }
        public List<FamilyHistoriesModel> FamilyMembers { get; set; }
        #endregion

        #region ART History
        public bool ARTBefore { get; set; }
        public List<ARTHistoryModel> ARTHistories { get; set; }
        #endregion

        #region Treatment for TB
        public bool TbStatus { get; set; }
        public int MdrTb { get; set; }
        public int TbClassification { get; set; }
        public int TbDiagnosis { get; set; }        // added in v2
        public int TbDrugSensitivity { get; set; } 
        public int TbRegimen { get; set; }
        public DateTime? TbStartDt { get; set; }
        public string TbTownship { get; set; }
        public string TbClinic { get; set; }
        public string TbNumber { get; set; }
        public int TbOutcome { get; set; }
        public DateTime? TbStopDt { get; set; }
        #endregion

        #region Outcome
        public int OutcomeType { get; set; }
        public string OutcomeDt { get; set; }
        public string OutcomeReportDt { get; set; }
        public string NewClinic { get; set; }
        #endregion

        #region Visits
        public List<VisitModel> Visits { get; set; }
        #endregion

        public DateTime ARTStartDt { get; set; }

        public PatientModel()
        {
            this.FamilyMembers = new List<FamilyHistoriesModel>();
            this.ARTHistories = new List<ARTHistoryModel>();
            this.Visits = new List<VisitModel>();
        }
    }
}
