using OpenMRSLite.Helpers;
using OpenMRSLite.Models.Local;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenMRSLite.Models.OpenMRS
{
    [Table("visit_detail")]
    public class VisitDetailModel
    {
        [Key]
        public int id { get; set; }
        public int visit_id { get; set; }
        public int patient_id { get; set; }
        public DateTime visit_date { get; set; }
        public DateTime? appointment_date { get; set; }
        public string prison { get; set; }
        public string art_regimen { get; set; }
        public string doses { get; set; }
        public string art_line { get; set; }
        public string regimen_change_type { get; set; }
        public string regimen_change_reason { get; set; }
        public string side_effect { get; set; }
        public string enrollment { get; set; }
        public string outcome { get; set; }
        public DateTime? reporting_outcome_date { get; set; }
        public DateTime? actual_outcome_date { get; set; }
        public string transfer_out_site { get; set; }
        public DateTime? reenroll_date { get; set; }
        public DateTime? art_stop_date { get; set; }
        public string art_stop_reason { get; set; }
        public DateTime? art_restart_date { get; set; }
        public string adherence { get; set; }
        public decimal? weight { get; set; }
        public decimal? height { get; set; }
        public string pregnancy { get; set; }
        public DateTime? edd { get; set; }
        public string family_planning { get; set; }
        public string who_stage { get; set; }
        public string performance { get; set; }
        public string cpt { get; set; }
        public string oi { get; set; }
        public string tb_status { get; set; }
        public string mdr_tb { get; set; }
        public string tb_classification { get; set; }
        public string tb_diagnosis { get; set; }
        public string tb_drug_sensitivity { get; set; }
        public string tb_regimen { get; set; }
        public DateTime? tb_start_date { get; set; }
        public string tb_township { get; set; }
        public string tb_clinic { get; set; }
        public string tb_number { get; set; }
        public string tb_outcome { get; set; }
        public DateTime? tb_outcome_date { get; set; }
        public string tb_screening_wt_loss { get; set; }
        public string tb_screening_nt_sweat { get; set; }
        public string tb_screening_fever { get; set; }
        public string tb_screening_cough { get; set; }
        public string tb_screening_no_sign { get; set; }
        public string refer_tb { get; set; }
        public string ipt_child_tb_contact { get; set; }
        public string ipt_2_year { get; set; }
        public string ipt_liver_disease { get; set; }
        public string ipt_eligible { get; set; }
        public string ipt_decision { get; set; }
        public DateTime? ipt_start_date { get; set; }
        public string ipt_reason { get; set; }
        public string ipt_outcome { get; set; }
        public DateTime? ipt_outcome_date { get; set; }
        public string hbsag { get; set; }
        public DateTime? hbsag_result_date { get; set; }
        public string hcv { get; set; }
        public DateTime? hcv_result_date { get; set; }
        public string cd4 { get; set; }
        public DateTime? cd4_collection_date { get; set; }
        public DateTime? cd4_result_date { get; set; }
        public string vl { get; set; }
        public DateTime? vl_collection_date { get; set; }
        public DateTime? vl_result_date { get; set; }
        public bool? vl_undetectable { get; set; }
        public string vl_plateform { get; set; }
        public string cr { get; set; }
        public DateTime? cr_collection_date { get; set; }
        public DateTime? cr_result_date { get; set; }
        public string hgb { get; set; }
        public DateTime? hgb_collection_date { get; set; }
        public DateTime? hgb_result_date { get; set; }
        public DateTime? date_created { get; set; }
        public DateTime? date_changed { get; set; }
        public string satellite { get; set; }
        //public string tpt_Type { get; set; }
        public VisitDetailModel() { }

        public VisitDetailModel(Models.Local.VisitModel v, string site, int ptId, int visitId, bool isStart, bool onART, 
            string enrollStr, OutcomeModel oc, bool wasReEntry)
        {
            visit_id = visitId;
            patient_id = ptId;
            visit_date = v.VisitDt;
            appointment_date = v.NextVisitDt;
            prison = v.Prison ? "Yes" : null;
            art_regimen = v.ArtDrugCombined;
            // Newer visits already end in "mg" ("300+300+400 mg"); older ones get the unit added.
            if (!string.IsNullOrEmpty(v.ArtDosageCombined))
                doses = v.ArtDosageCombined.Contains("mg") ? v.ArtDosageCombined : string.Concat(v.ArtDosageCombined, " mg");
            if (v.ArtLine > 0)
                art_line = GlobalVars.ArtLineDict[v.ArtLine];
            
            if (isStart && v.ArtChangeType==2)
                regimen_change_type = "Start";
            else if (v.ArtChangeType > 0)
                regimen_change_type = GlobalVars.ArtTypeDict[v.ArtChangeType];
            
            if ((v.ArtChangeType == GlobalVars.ART_SUB || v.ArtChangeType == GlobalVars.ART_RESTART_SUB) && v.ArtReason > 0)
                regimen_change_reason = GlobalVars.ArtSubReasonDict[v.ArtReason];
            else if ((v.ArtChangeType == GlobalVars.ART_SWITCH || v.ArtChangeType == GlobalVars.ART_RESTART_SWITCH) && v.ArtReason > 0)
                regimen_change_reason = GlobalVars.ArtSwitchReasonDict[v.ArtReason];
            else if (v.ArtChangeType == GlobalVars.ART_STOP && v.ArtReason > 0)
            {
                regimen_change_reason = GlobalVars.ArtStopReasonDict[v.ArtReason];
                art_stop_date = v.VisitDt;
                art_stop_reason = regimen_change_reason;
            }

            if (v.ArtChangeType == GlobalVars.ART_RESTART || v.ArtChangeType == GlobalVars.ART_RESTART_SUB || v.ArtChangeType == GlobalVars.ART_RESTART_SWITCH)
                art_restart_date = v.VisitDt;

            side_effect = v.ARTSideEffects == string.Empty ? null : v.ARTSideEffects;
            if (side_effect != null && side_effect.Length > 0)
            {
                foreach(var pair in GlobalVars.sideEffectsDict)
                    side_effect = side_effect.Replace(pair.Key, pair.Value);
                side_effect.Replace(',', '|');
            }
            // enrollment
            enrollment = enrollStr;
            if (wasReEntry)
            {
                reenroll_date = v.VisitDt;
            }
                
            if (oc != null)
            {
                if (oc.OutcomeType == 1 || oc.OutcomeType == 3)
                {
                    outcome = GlobalVars.OutcomeTypeDict[oc.OutcomeType];
                    reporting_outcome_date = oc.OutcomeReportDt.HasValue ? oc.OutcomeReportDt.Value : oc.OutcomeDt;
                    actual_outcome_date = oc.OutcomeDt;
                    transfer_out_site = oc.NewClinic;
                }                    
            }

            switch(v.ARTAdherence)
            {
                case 1:
                    adherence = ">95%";
                    break;
                case 2:
                    adherence = "80-95%";
                    break;
                case 3:
                    adherence = "<80%";
                    break;
            }
            weight = v.Weight;
            height = v.Height;
            pregnancy = v.Pregnancy ? "Yes" : "No";
            edd = v.EDD;
            if (v.FamilyPlanning > 0)
                family_planning = GlobalVars.FamilyPlanningDict[v.FamilyPlanning];
            if (v.WHOStage > 0)
                who_stage = $"WHO stage {v.WHOStage}";
            cpt = v.CPT ? "Yes" : "No";
            oi = v.OI;
            if (oi != null && oi.Length > 0)
            {
                foreach(var pair in GlobalVars.oiDcit)
                    oi = oi.Replace(pair.Key, pair.Value);
            }
            if (v.TBStatus == GlobalVars.TB_TB)
                tb_status = "Yes";
            else if (v.TBStatus == GlobalVars.TB_NoTB)
                tb_status = "No";
            mdr_tb = v.MdrTb ? "Yes" : "No";
            if (v.TbClassification > 0)
                tb_classification = GlobalVars.TbClassificationDict[v.TbClassification];
            if (v.TbDiagnosis > 0)
                tb_diagnosis = GlobalVars.TbDiagnosisDict[v.TbDiagnosis];
            if (v.TbDrugSensitivity > 0)
                tb_drug_sensitivity = GlobalVars.TbDrugSensitivityDict[v.TbDrugSensitivity];
            if (v.TbRegimen > 0)
                tb_regimen = GlobalVars.TbRegimenDict[v.TbRegimen];
            tb_start_date = v.TbStartDt;
            tb_township = v.TbTownship;
            tb_clinic = v.TbClinic;
            tb_number = v.TbNumber;
            if (v.TbOutcome > 0)
                tb_outcome = GlobalVars.TbOutcomeDict[v.TbOutcome];
            tb_outcome_date = v.TbStopDt;
            if (v.TbScreening_WtLoss.HasValue)
                tb_screening_wt_loss = v.TbScreening_WtLoss.Value ? "Yes" : "No";
            if (v.TbScreening_NtSweat.HasValue)
                tb_screening_nt_sweat = v.TbScreening_NtSweat.Value ? "Yes" : "No";
            if (v.TbScreening_Fever.HasValue)
                tb_screening_fever = v.TbScreening_Fever.Value ? "Yes" : "No";
            if (v.TbScreening_Cough.HasValue)
                tb_screening_cough = v.TbScreening_Cough.Value ? "Yes" : "No";
            if (v.TbScreening_NoSign.HasValue)
                tb_screening_no_sign = v.TbScreening_NoSign.Value ? "Yes" : "No";
            if (v.ReferTB.HasValue)
                refer_tb = v.ReferTB.Value ? "Yes" : "No";
            if (v.IPTChildTBContact.HasValue)
                ipt_child_tb_contact = v.IPTChildTBContact.Value ? "Yes" : "No";
            if (v.IPT2Years.HasValue)
                ipt_2_year = v.IPT2Years.Value ? "Yes" : "No";
            if (v.IPTLiverDisease.HasValue)
                ipt_liver_disease = v.IPTLiverDisease.Value ? "Yes" : "No";
            if (v.IPTEligible.HasValue)
                ipt_eligible = v.IPTEligible.Value ? "Yes" : "No";
            if (v.IPTDecision.HasValue)
                ipt_decision = v.IPTDecision.Value ? "Yes" : "No";
            ipt_start_date = v.IPTStartDt;
            if (v.IPTReason > 0)
                ipt_reason = GlobalVars.IptNoDict[v.IPTReason];
            if (v.IPTOutcome > 0)
                ipt_outcome = GlobalVars.IptOutcomeDict[v.IPTOutcome];
            ipt_outcome_date = v.IPTOutcomeDt;
            if (v.HBV.HasValue)
                hbsag = v.HBV.Value ? "Reactive" : "Non-Reactive";
            hbsag_result_date = v.HBVResultDt;

            if (v.HCV.HasValue)
                hcv = v.HCV.Value ? "Reactive" : "Non-Reactive";
            hcv_result_date = v.HCVResultDt;

            if (v.CD4.HasValue)
                cd4 = v.CD4.Value.ToString();
            cd4_collection_date = v.CD4SampleCollectDt;
            cd4_result_date = v.CD4ResultDt;
            if (v.VL.HasValue)
                vl = v.VL.Value.ToString();
            vl_collection_date = v.VLSampleCollectDt;
            vl_result_date = v.VLResultDt;
            //vl_undetectable = 
            if (v.Cr.HasValue)
                cr = v.Cr.Value.ToString("N2");
            if (v.Hb.HasValue)
                hgb = v.Hb.Value.ToString("N2");

            date_created = DateTime.Now;
            date_changed = DateTime.Now;
            satellite = site;
        }
    }
}
