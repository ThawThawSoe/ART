using SQLite;
using System;

namespace OpenMRSLite.Models.V2
{
    [Table("Visits")]
    public class VisitModel : BaseModel
    {
        #region V1 Properties
        [PrimaryKey]
        public int VisitID { get; set; }

        public int PatientID { get; set; }
        public string VisitDt { get; set; }
        public string NextVisitDt { get; set; }
        public Decimal Weight { get; set; }
        public int Height { get; set; }
        public int WHOStage { get; set; }
        public bool Pregnancy { get; set; }
        public string EDD { get; set; }
        public int FamilyPlanning { get; set; }
        public string OI { get; set; }
        public string OiOther { get; set; }
        public bool CPT { get; set; }
        public bool TBStatus { get; set; }
        public bool IPT { get; set; }
        public string ARTDrug { get; set; }
        public string ARTDosage { get; set; }
        public int ArtType { get; set; }
        public int ArtReason { get; set; }
        public string ArtOther { get; set; }
        public int ArtRegimen { get; set; }
        public int ARTAdherence { get; set; }
        public string ARTSideEffects { get; set; }
        public Decimal? Hb { get; set; }
        public Decimal? AST { get; set; }
        public Decimal? ALT { get; set; }
        public Decimal? TLC { get; set; }
        public Decimal? Cr { get; set; }
        public int? CD4 { get; set; }
        public int VLResult { get; set; }
        public int? VL { get; set; }
        #endregion

        #region Extension form V1
        public int ArtDispense { get; set; }
        public DateTime? HbOrderDt { get; set; }
        public DateTime? ASTOrderDt { get; set; }
        public DateTime? ALTOrderDt { get; set; }
        public DateTime? TLCOrderDt { get; set; }
        public DateTime? CrOrderDt { get; set; }
        public DateTime? CD4OrderDt { get; set; }
        public DateTime? VLOrderDt { get; set; }

        public DateTime? HbResultDt { get; set; }
        public DateTime? ASTResultDt { get; set; }
        public DateTime? ALTResultDt { get; set; }
        public DateTime? TLCResultDt { get; set; }
        public DateTime? CrResultDt { get; set; }
        public string CD4ResultDt { get; set; }
        public string VLResultDt { get; set; }

        public int? HbCollectDt { get; set; }   // WBC
        public bool? ASTCollectDt { get; set; }  // HCV
        public string ALTCollectDt { get; set; } // IPT Start Dt
        public DateTime? TLCCollectDt { get; set; }
        public DateTime? CrCollectDt { get; set; }
        public string CD4CollectDt { get; set; }
        public string VLCollectDt { get; set; }

        public int? HbShipDt { get; set; }      // Platelet
        public bool? ASTShipDt { get; set; }    // HBV
        public DateTime? ALTShipDt { get; set; }
        public DateTime? TLCShipDt { get; set; }
        public DateTime? CrShipDt { get; set; }
        public DateTime? CD4ShipDt { get; set; }
        public DateTime? VLShipDt { get; set; }
        #endregion

        #region TB IPT
        public int TbAssessment { get; set; }
        public bool MdrTb { get; set; }
        public int TbClassification { get; set; }
        public int TbDiagnosis { get; set; }
        public int TbDrugSensitivity { get; set; }
        public int TbRegimen { get; set; }
        public string TbStartDt { get; set; }
        public string TbTownship { get; set; }
        public string TbClinic { get; set; }
        public string TbNumber { get; set; }
        public int TbOutcome { get; set; }
        public string TbStopDt { get; set; }

        public bool? TbScreening_WtLoss { get; set; }
        public bool? TbScreening_NtSweat { get; set; }
        public bool? TbScreening_Fever { get; set; }
        public bool? TbScreening_Cough { get; set; }
        public bool? TbScreening_NoSign { get; set; }
        public bool? ReferTB { get; set; }
        public bool? IPTChildTBContact { get; set; }
        public bool? IPT2Years { get; set; }
        public bool? IPTLiverDisease { get; set; }
        public bool? IPTEligible { get; set; }
        public bool? IPTDecision { get; set; }
        public int IPTReason { get; set; }
        public int IPTOutcome { get; set; }
        public string IPTOutcomeDt { get; set; }     
        #endregion

        #region ArtDrug
        public string ArtDrugName1 { get; set; }
        public string ArtDrugDose1 { get; set; }
        public int? ArtDrugDispense1 { get; set; }
        public string ArtDrugName2 { get; set; }
        public string ArtDrugDose2 { get; set; }
        public int? ArtDrugDispense2 { get; set; }
        public string ArtDrugName3 { get; set; }
        public string ArtDrugDose3 { get; set; }
        public int? ArtDrugDispense3 { get; set; }
        public string ArtDrugName4 { get; set; }
        public string ArtDrugDose4 { get; set; }
        public int? ArtDrugDispense4 { get; set; }
        public string ArtDrugName5 { get; set; }
        public string ArtDrugDose5 { get; set; }
        public int? ArtDrugDispense5 { get; set; }
        #endregion

    }
}
