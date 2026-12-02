using OpenMRSLite.Helpers;
using OpenMRSLite.Helpers.PSI;
using OpenMRSLite.Models.OpenMRS;
using SQLite;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using TableAttribute = SQLite.TableAttribute;

namespace OpenMRSLite.Models.Local
{
    [Table("Visits")]
    public class VisitModel : ICloneable, INotifyPropertyChanged
    {
        [PrimaryKey, AutoIncrement]
        public int? VisitID { get; set; }

        // Stable identity that survives export/import and re-numbering, and what
        // the hub stores as visit.source_ref. New rows get one from the
        // initialiser; rows predating v5 are filled in by
        // LocalDb.BackfillUuids().
        [Indexed(Name = "IX_Visits_Uuid", Order = 1)]
        public Guid Uuid { get; set; } = Guid.NewGuid();

        // When this row last changed, for incremental sync. See the note on
        // PatientModel.LastUpdated - database triggers maintain it.
        [Indexed(Name = "IX_Visits_LastUpdated", Order = 1)]
        public DateTime? LastUpdated { get; set; }
        public int PatientId { get; set; }
        
        public DateTime VisitDt { get; set; }
        public DateTime NextVisitDt { get; set; }
        public Decimal Weight { get; set; }
        public int Height { get; set; }
        public int WHOStage { get; set; }
        public bool Pregnancy { get; set; }
        public DateTime? EDD { get; set; }
        public int FamilyPlanning { get; set; }
        public bool CPT { get; set; }
        public bool Prison { get; set; }
        public string OI { get; set; }
        public string OiOther { get; set; }
        

        #region TB & IPT
        public int TBStatus { get; set; }
        public bool MdrTb { get; set; }
        public int TbClassification { get; set; }
        public int TbDiagnosis { get; set; }
        public int TbDrugSensitivity { get; set; }
        public int TbRegimen { get; set; }
        public DateTime? TbStartDt { get; set; }
        public string TbTownship { get; set; }
        public string TbClinic { get; set; }
        public string TbNumber { get; set; }
        public int TbOutcome { get; set; }
        public DateTime? TbStopDt { get; set; }
        public bool IPT { get; set; }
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
        public DateTime? IPTStartDt { get; set; }
        public int IPTOutcome { get; set; }

        public int TptType { get; set; }
        public DateTime? IPTOutcomeDt { get; set; }
        #endregion

        #region ART Regimen
        public int ArtDrugCount { get; set; } = 0;      // How many different FDC drugs
        public string ArtDrugCombined { get; set; } = string.Empty; // Combined Drugs Text
        public string ArtDosageCombined { get; set; } = string.Empty; // Combined Dose Text
        public int ArtChangeType { get; set; }
        public int ArtReason { get; set; }
        public string ArtOther { get; set; }
        public int ArtLine { get; set; }
        public int ARTAdherence { get; set; }
        public string ARTSideEffects { get; set; }
        public string ARTSideEffectsOther { get; set; }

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

        #region Lab
        public int? CD4 { get; set; }
        public DateTime? CD4SampleCollectDt { get; set; }
        public DateTime? CD4ResultDt { get; set; }
        public int VLResult { get; set; }
        public int? VL { get; set; }
        public int? VLReason { get; set; }
        private string _vLReasonOther;
        public string VLReasonOther
        {
            get => _vLReasonOther;
            set
            {
                if (_vLReasonOther != value)
                {
                    _vLReasonOther = value;
                    OnPropertyChanged(nameof(VLReasonOther));
                }
            }
        }
        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
        public int? Specimentype { get; set; }
        public DateTime? VLSampleCollectDt { get; set; }
        public DateTime? VLResultDt { get; set; }
        public bool? HBV { get; set; }
        public DateTime? HBVSampleDt { get; set; }
        public DateTime? HBVResultDt { get; set; }
        public bool? HCV { get; set; }
        public DateTime? HCVSampleDt { get; set; }
        public DateTime? HCVResultDt { get; set; }

        public Decimal? Hb { get; set; }
        public Decimal? AST { get; set; }
        public Decimal? ALT { get; set; }
        public Decimal? TLC { get; set; }
        public Decimal? Cr { get; set; }
        public int? WBC { get; set; }
        public int? Platelet { get; set; }
        public string CXR { get; set; }
        public string CXR_OTHER { get; set; }
        public Decimal? RBS { get; set; }
        public string Gene_Xpert { get; set; }
        public string Sputum { get; set; }

        #endregion


        #region creator and changed_by
        public int creator { get; set; }
        public DateTime date_created { get; set; }
        public int? changed_by { get; set; }
        public DateTime? date_changed { get; set; }

        #endregion
        public VisitModel()
        {
            VisitDt = DateTime.Now;
            NextVisitDt = DateTime.Now.AddDays(GlobalVars.LFU_COUNT);
        }

        public VisitModel(PsiVisitModel data)
        {
            //data.patientid
            VisitDt = data.lastVisitDate;
            Prison = false;
            NextVisitDt = data.nextVisitDate.HasValue ? data.nextVisitDate.Value : data.lastVisitDate.AddDays(GlobalVars.LFU_COUNT);
            if (data.weight != null && data.weight.HasValue) Weight = data.weight.Value;
            CPT = data.cpt.Value;
            if (data.who != null && data.who != string.Empty) WHOStage = GlobalVars.PsiWhoDict[data.who];
            if (GlobalVars.RevAdherenceDict.ContainsKey(data.adherence)) ARTAdherence = GlobalVars.RevAdherenceDict[data.adherence];
            //if (data.adherence == GlobalVars.AD_95) ARTAdherence = 1;
            //else if (data.adherence == GlobalVars.AD_8095) ARTAdherence = 2;
            //else if (data.adherence == GlobalVars.AD_80) ARTAdherence = 3;
            ArtDrugDispense1 = data.monthDispensing;

            if (!string.IsNullOrEmpty(data.tbStatus))
            {
                if (data.tbStatus == GlobalVars.PSI_TB_RX)
                    TBStatus = GlobalVars.TB_TB;
                else if (data.tbStatus.Equals(GlobalVars.PSI_TB_NOSIGNS,StringComparison.OrdinalIgnoreCase) 
                    || data.tbStatus.Equals(GlobalVars.PSI_PRESUMPTIVE_TB, StringComparison.OrdinalIgnoreCase))
                {
                    TBStatus = GlobalVars.TB_NoTB;
                    if (data.tbDiagnosisDt != null && data.tbDiagnosisDt.HasValue)
                    {
                        ReferTB = true;
                    }
                }
            }
            else TBStatus = GlobalVars.TB_NAD;

            IPTDecision = data.tptDecision;
            if (data.tptDecision != null && data.tptDecision.HasValue) IPT = data.tptDecision.Value;

            // ipt start date field is not contained in psi excel
            if (IPTDecision == true) IPTStartDt = VisitDt;
            else if (IPTDecision == false)
            {
                if (GlobalVars.RevIptNoDict.ContainsKey(data.tptReason))
                    IPTReason = GlobalVars.RevIptNoDict[data.tptReason];
            }

            if (!string.IsNullOrEmpty(data.tptEvalution))
            {
                if (data.tptEvalution.Equals(GlobalVars.PSI_TPTEval_ALCOHOLUSE, StringComparison.OrdinalIgnoreCase))
                {
                    IPTLiverDisease = true;
                }
                else if (data.tptEvalution.Equals(GlobalVars.PSI_TPTEval_ELIGIBLE_NO, StringComparison.OrdinalIgnoreCase))
                {
                    IPTEligible = false;
                }
                else if (data.tptEvalution.Equals(GlobalVars.PSI_TPTEval_ELIGIBLE_YES, StringComparison.OrdinalIgnoreCase))
                {
                    IPTEligible = true;
                }
            }

            if (GlobalVars.RevIptOutcomeDict.ContainsKey(data.tptOutcome))
            {
                IPTOutcome = GlobalVars.RevIptOutcomeDict[data.tptOutcome];
                IPTOutcomeDt = data.tptOutcomeDt != null? data.tptOutcomeDt : VisitDt;
                /*if (data.note != null && data.note != ""
                    && (data.note.IndexOf("IPT", StringComparison.OrdinalIgnoreCase) != -1 || data.note.IndexOf("TPT", StringComparison.OrdinalIgnoreCase) != -1))//IPT Complete / Completed
                {
                    if (data.note.Contains(".") || data.note.Contains("/"))
                    {
                        var strArr = data.note.Split(' ');
                        if (strArr.Length > 1)
                        {
                            try
                            {
                                int[] dtArr = new int[3];
                                int i = 0;
                                foreach (var d in strArr[0].Split(new char[] { '/', '.' }))
                                {
                                    dtArr[i] = Int32.Parse(d);
                                    i++;
                                }
                                DateTime outDt = new DateTime(dtArr[2], dtArr[1], dtArr[0]);
                                IPTOutcomeDt = outDt;
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine(data.note + " :: For IPT Start date parse:> " + ex.Message);
                            }
                        }
                    }
                }*/
            }
        }

        public void GetArt(PsiArtStatusModel art)
        {
            ArtLine = ARTRegimenHelper.PsiArtLineMap[art.status];
            ArtDrugCombined = ARTRegimenHelper.PsiArtCommentMap[art.statusDetail];
            var drugs = ArtDrugCombined.Split('+');

            if (art.statusDetail.Contains("400"))
                ArtDosageCombined = "300/300/400";
            else ArtDosageCombined = ARTRegimenHelper.ArtDosageDict[ArtDrugCombined];
            var doses = ArtDosageCombined.Split('+');

            //LocalVisit.ArtDosageCombined
            if (drugs.Length > 3)
            {
                ArtDrugName4 = drugs[3];
                ArtDrugDose4 = doses[3];
            }
            if (drugs.Length > 2)
            {
                ArtDrugName3 = drugs[2];
                ArtDrugDose3 = doses[2];
            }
            if (drugs.Length > 1)
            {
                ArtDrugName2 = drugs[1];
                ArtDrugDose2 = doses[1];
            }
            if (drugs.Length > 0)
            {
                ArtDrugName1 = drugs[0];
                ArtDrugDose1 = doses[0];
            }
        }
        public VisitModel(V2.VisitModel old)
        {
            PatientId = old.PatientID;
            VisitDt = DateTime.Parse(old.VisitDt);
            NextVisitDt = DateTime.Parse(old.NextVisitDt);
            Weight = old.Weight;
            WHOStage = old.WHOStage;
            Pregnancy = old.Pregnancy;

            EDD = null;
            if (old.EDD != null)
                EDD = DateTime.Parse(old.EDD);

            FamilyPlanning = old.FamilyPlanning;
            OI = old.OI;
            OiOther = old.OiOther;
            CPT = old.CPT;

            #region TB & IPT
            TBStatus = old.TbAssessment;
            MdrTb = old.MdrTb;
            TbClassification = old.TbClassification;
            TbDiagnosis = old.TbDiagnosis;
            TbDrugSensitivity = old.TbDrugSensitivity;
            TbRegimen = old.TbRegimen;

            TbStartDt = null;
            if (old.TbStartDt != null)
                TbStartDt = DateTime.Parse(old.TbStartDt);
            TbTownship = old.TbTownship;
            TbClinic = old.TbClinic;
            TbNumber = old.TbNumber;
            TbOutcome = old.TbOutcome;

            TbStopDt = null;
            if (old.TbStopDt != null)
                TbStopDt = DateTime.Parse(old.TbStopDt);

            TbScreening_WtLoss = old.TbScreening_WtLoss;
            TbScreening_NtSweat = old.TbScreening_NtSweat;
            TbScreening_Fever = old.TbScreening_Fever;
            TbScreening_Cough = old.TbScreening_Cough;
            TbScreening_NoSign = old.TbScreening_NoSign;
            ReferTB = old.ReferTB;

            IPTChildTBContact = old.IPTChildTBContact;
            IPT2Years = old.IPT2Years;
            IPTLiverDisease = old.IPTLiverDisease;
            IPTEligible = old.IPTEligible;
            IPTDecision = old.IPTDecision;
            IPTReason = old.IPTReason;

            IPTStartDt = null;
            if (old.ALTCollectDt != null)
                IPTStartDt = DateTime.Parse(old.ALTCollectDt);

            IPTOutcome = old.IPTOutcome;
            IPT = old.IPT;

            IPTOutcomeDt = null;
            if (old.IPTOutcomeDt != null)
                IPTOutcomeDt = DateTime.Parse(old.IPTOutcomeDt);
            #endregion

            #region ART Regimen
            ArtDrugCount = 1;
            if (old.ArtDrugName2 != null && old.ArtDrugName2.Length > 0)
                ArtDrugCount = 2;

            ArtDrugCombined = old.ARTDrug ?? string.Empty;
            if (ArtDrugCount > 1)
                ArtDrugCombined += string.Format("+{0}", old.ArtDrugName2);

            ArtDosageCombined = old.ARTDosage ?? string.Empty;
            if (ArtDrugCount > 1)
                ArtDosageCombined += string.Format("+{0}", old.ArtDrugDose2);

            if (string.IsNullOrEmpty(ArtDrugCombined))
                ArtDrugCount = 0;

            ArtChangeType = old.ArtType;
            ArtReason = old.ArtReason;
            ArtOther = old.ArtOther;
            ArtLine = old.ArtRegimen;
            ARTAdherence = old.ARTAdherence;
            ARTSideEffects = old.ARTSideEffects;

            ArtDrugName1 = old.ARTDrug;
            ArtDrugDose1 = old.ARTDosage;
            ArtDrugName2 = old.ArtDrugName2;
            ArtDrugDose2 = old.ArtDrugDose2;
            #endregion

            #region Lab
            CD4 = old.CD4;

            CD4SampleCollectDt = null;
            if (old.CD4CollectDt != null)
                CD4SampleCollectDt = DateTime.Parse(old.CD4CollectDt);

            CD4ResultDt = null;
            if (old.CD4ResultDt != null)
                CD4ResultDt = DateTime.Parse(old.CD4ResultDt);

            VL = old.VL;
            VLSampleCollectDt = null;
            if (old.VLCollectDt != null)
                VLSampleCollectDt = DateTime.Parse(old.VLCollectDt);
            VLResultDt = null;
            if (old.VLResultDt != null)
                VLResultDt = DateTime.Parse(old.VLResultDt);

            HBV = old.ASTShipDt;
            HCV = old.ASTCollectDt;
            Hb = old.Hb;
            AST = old.AST;
            ALT = old.ALT;
            TLC = old.TLC;
            Cr = old.Cr;

            WBC = old.HbCollectDt;
            Platelet = old.HbShipDt;
            #endregion
        }

        public VisitModel(VisitDetailModel v, List<DrugOrderProcessedModel> dops)
        {
            VisitDt = v.visit_date;
            NextVisitDt = v.appointment_date.HasValue ? v.appointment_date.Value : v.visit_date.AddDays(GlobalVars.LFU_COUNT);
            Prison = v.prison == "Yes" ? true : false;

            // ART
            if (dops.Count > 0)
            {
                var dop = dops.First();
                ArtDrugCombined = dop.drug_regimen;
                var drugs = dop.drug_regimen.Split('+');
                var doses = dop.dose_regimen.Replace(" mg", string.Empty).Split('+');
                if (drugs.Length > 3)
                {
                    ArtDrugName4 = drugs[3];
                    ArtDrugDose4 = doses[3];
                }
                if (drugs.Length > 2)
                {
                    ArtDrugName3 = drugs[2];
                    ArtDrugDose3 = doses[2];
                }
                if (drugs.Length > 1)
                {
                    ArtDrugName2 = drugs[1];
                    ArtDrugDose2 = doses[1];
                }
                if (drugs.Length > 0)
                {
                    ArtDrugName1 = drugs[0];
                    ArtDrugDose1 = doses[0];
                }

                if (dop.regimen_change_type.Contains("Restart Switch"))
                    ArtChangeType = GlobalVars.ART_RESTART_SWITCH;
                else if (dop.regimen_change_type.Contains("Restart Substitute"))
                    ArtChangeType = GlobalVars.ART_RESTART_SUB;
                else if (dop.regimen_change_type.Contains("Switch"))
                    ArtChangeType = GlobalVars.ART_SWITCH;
                else if (dop.regimen_change_type.Contains("Substitute"))
                    ArtChangeType = GlobalVars.ART_SUB;
                else if (dop.regimen_change_type.Contains("Stop"))
                    ArtChangeType = GlobalVars.ART_STOP;
                else if (dop.regimen_change_type.Contains("Restart"))
                    ArtChangeType = GlobalVars.ART_RESTART;
                else if (dop.regimen_change_type.Contains("Continue"))
                    ArtChangeType = GlobalVars.ART_Tx;

                if (dop.type_of_regimen.Contains("First"))
                    ArtLine = 1;
                else if (dop.type_of_regimen.Contains("Second"))
                    ArtLine = 2;
                else if (dop.type_of_regimen.Contains("Third"))
                    ArtLine = 3;
            }
            else if (v.art_stop_date != null)
                ArtChangeType = GlobalVars.ART_STOP;
            else
                ArtChangeType = GlobalVars.ART_PRE;

            if (v.adherence != null && GlobalVars.RevAdherenceDict.ContainsKey(v.adherence))
                ARTAdherence = GlobalVars.RevAdherenceDict[v.adherence];
            Weight = v.weight.HasValue ? v.weight.Value : 0;
            if (v.height.HasValue)
                Height = Decimal.ToInt32(v.height.Value);
            Pregnancy = v.pregnancy == "Yes" ? true : false;
            EDD = v.edd;
            if (v.family_planning != null && GlobalVars.RevFamilyPlanningDict.ContainsKey(v.family_planning))
                FamilyPlanning = GlobalVars.RevFamilyPlanningDict[v.family_planning];
            if (v.who_stage != null && GlobalVars.RevWhoDict.ContainsKey(v.who_stage))
                WHOStage = GlobalVars.RevWhoDict[v.who_stage];
            CPT = v.cpt == "Yes" ? true : false;
            if (v.oi != null && v.oi.Length > 0)
            {
                var OiList = v.oi.Split('|');
                List<string> newOiList = new List<string>();
                bool IsOther = false;
                foreach (var oi in OiList)
                {
                    if (GlobalVars.RevOiDcit.ContainsKey(oi))
                        newOiList.Add(GlobalVars.RevOiDcit[oi]);
                    else
                        IsOther = true;
                }
                if (IsOther)
                    newOiList.Add("Other");
                OI = String.Join("|", newOiList);
            }

            if (v.tb_status != null)
                TBStatus = v.tb_status == "Yes" ? GlobalVars.TB_TB : GlobalVars.TB_NoTB;
            else
                TBStatus = GlobalVars.TB_NAD;

            // TB
            MdrTb = v.mdr_tb == "Yes" ? true : false;
            if (v.tb_classification != null && GlobalVars.RevTbClassificationDict.ContainsKey(v.tb_classification))
                TbClassification = GlobalVars.RevTbClassificationDict[v.tb_classification];
            if (v.tb_diagnosis != null && GlobalVars.RevTbDiagnosisDict.ContainsKey(v.tb_diagnosis))
                TbDiagnosis = GlobalVars.RevTbDiagnosisDict[v.tb_diagnosis];
            if (v.tb_drug_sensitivity != null && GlobalVars.RevTbDrugSensitivityDict.ContainsKey(v.tb_drug_sensitivity))
                TbDrugSensitivity = GlobalVars.RevTbDrugSensitivityDict[v.tb_drug_sensitivity];
            if (v.tb_regimen != null && GlobalVars.RevTbRegimenDict.ContainsKey(v.tb_regimen))
                TbRegimen = GlobalVars.RevTbRegimenDict[v.tb_regimen];
            TbStartDt = v.tb_start_date;
            TbTownship = v.tb_township;
            TbClinic = v.tb_clinic;
            TbNumber = v.tb_number;
            if (v.tb_outcome != null && GlobalVars.RevTbOutcomeDict.ContainsKey(v.tb_outcome))
                TbOutcome = GlobalVars.RevTbOutcomeDict[v.tb_outcome];
            TbStopDt = v.tb_outcome_date;
            if (v.tb_screening_wt_loss != null && v.tb_screening_wt_loss.Length > 0)
                TbScreening_WtLoss = v.tb_screening_wt_loss == "Yes" ? true : false;
            if (v.tb_screening_nt_sweat != null && v.tb_screening_nt_sweat.Length > 0)
                TbScreening_NtSweat = v.tb_screening_nt_sweat == "Yes" ? true : false;
            if (v.tb_screening_fever != null && v.tb_screening_fever.Length > 0)
                TbScreening_Fever = v.tb_screening_fever == "Yes" ? true : false;
            if (v.tb_screening_cough != null && v.tb_screening_cough.Length > 0)
                TbScreening_Cough = v.tb_screening_cough == "Yes" ? true : false;
            if (v.tb_screening_no_sign != null && v.tb_screening_no_sign.Length > 0)
                TbScreening_NoSign = v.tb_screening_no_sign == "Yes" ? true : false;
            if (v.refer_tb != null && v.refer_tb.Length > 0)
                ReferTB = v.refer_tb == "Yes" ? true : false;
            if (v.ipt_child_tb_contact != null && v.ipt_child_tb_contact.Length > 0)
                IPTChildTBContact = v.ipt_child_tb_contact == "Yes" ? true : false;
            if (v.ipt_2_year != null && v.ipt_2_year.Length > 0)
                IPT2Years = v.ipt_2_year == "Yes" ? true : false;
            if (v.ipt_liver_disease != null && v.ipt_liver_disease.Length > 0)
                IPTLiverDisease = v.ipt_liver_disease == "Yes" ? true : false;
            if (v.ipt_eligible != null && v.ipt_eligible.Length > 0)
                IPTEligible = v.ipt_eligible == "Yes" ? true : false;
            if (v.ipt_decision != null && v.ipt_decision.Length > 0)
                IPTDecision = v.ipt_decision == "Yes" ? true : false;
            IPTStartDt = v.ipt_start_date;
            if (v.ipt_reason != null && GlobalVars.RevIptNoDict.ContainsKey(v.ipt_reason))
                IPTReason = GlobalVars.RevIptNoDict[v.ipt_reason];
            if (v.ipt_outcome != null && GlobalVars.RevIptOutcomeDict.ContainsKey(v.ipt_outcome))
                IPTOutcome = GlobalVars.RevIptOutcomeDict[v.ipt_outcome];
            IPTOutcomeDt = v.ipt_outcome_date;

            // Lab
            if (v.hbsag != null && v.hbsag.Length > 0)
            {
                HBV = v.hbsag == "Yes" ? true : false;
                HBVResultDt = v.hbsag_result_date;
            }
            if (v.hcv != null && v.hcv.Length > 0)
            {
                HCV = v.hcv == "Yes" ? true : false;
                HCVResultDt = v.hcv_result_date;
            }
            int labResult = 0;
            if (v.cd4 != null && int.TryParse(v.cd4, out labResult))
            {
                CD4 = labResult;
                CD4SampleCollectDt = v.cd4_collection_date;
                CD4ResultDt = v.cd4_result_date;
            }
            labResult = 0;
            if (v.vl != null && int.TryParse(v.vl, out labResult))
            {
                VL = labResult;
                VLSampleCollectDt = v.vl_collection_date;
                VLResultDt = v.vl_result_date;
            }
            decimal fResult = 0;
            if (v.cr != null && decimal.TryParse(v.cr, out fResult))
                Cr = fResult;
            fResult = 0;
            if (v.hgb != null && decimal.TryParse(v.hgb, out fResult))
                Hb = fResult;
        }

        public object Clone()
        {
            return this.MemberwiseClone();
        }

        public VisitModel guessNextVisit()
        {
            var v = this.Clone() as VisitModel;
            v.VisitID = null;
            // A clone is a memberwise copy, so it carries this visit's Uuid. That
            // is right when Clone() is used to edit a visit, but this is a new
            // visit and the Uuid is what the hub stores as visit.source_ref -
            // leaving it would make two visits one record on the server.
            v.Uuid = Guid.NewGuid();
            v.VisitDt = v.NextVisitDt > DateTime.Now.Date ? DateTime.Now.Date : v.NextVisitDt;
            v.NextVisitDt = v.VisitDt.AddDays(GlobalVars.LFU_COUNT);

            #region TB & IPT
            // if TB Tx is done
            if (v.TbStartDt.HasValue && v.TbStopDt.HasValue)
            {
                clearTBTx(v);
            }
            // if TB Tx is completed
            else if (v.TbStartDt.HasValue && !v.TbStopDt.HasValue && v.TbStartDt.Value.AddDays(168) < v.VisitDt)
            {
                v.TbStopDt = v.TbStartDt.Value.AddMonths(6);
            }

            // if IPT is completed
            if (v.IPTStartDt.HasValue && v.IPTOutcomeDt.HasValue)
            {
                clearIPT(v);
            }
            // if IPT is completed
            else if (v.IPTStartDt.HasValue && !v.IPTOutcomeDt.HasValue)
            {
                
                if (v.TptType == 1 && v.IPTStartDt.Value.AddDays(168) < v.VisitDt)
                {
                    v.IPTOutcome = 2;   // Complete
                    v.IPTOutcomeDt = v.IPTStartDt.Value.AddDays(168);
                }
                else if (v.TptType == 2 && v.IPTStartDt.Value.AddDays(84) < v.VisitDt)
                {
                    v.IPTOutcome = 1;   // Complete
                    v.IPTOutcomeDt = v.IPTStartDt.Value.AddDays(84);
                }
            }
            #endregion

            #region ART

            #endregion

            #region Lab
            v.CD4 = null;
            v.CD4SampleCollectDt = null;
            v.CD4ResultDt = null;

            v.VL = null;
            v.VLSampleCollectDt = null;
            v.VLResultDt = null;

            v.HBV = null;
            v.HCV = null;
            v.Hb = null;
            v.AST = null;
            v.ALT = null;
            v.TLC = null;
            v.Cr = null;

            v.WBC = null;
            v.Platelet = null;
            #endregion

            return v;
        }

        #region Clear Functions
        public void clearTBTx(VisitModel v)
        {
            v.TBStatus = GlobalVars.TB_NAD;
            v.TbClassification = 0;
            v.TbDiagnosis = 0;
            v.TbDrugSensitivity = 0;
            v.TbRegimen = 0;
            v.TbStartDt = null;
            v.TbTownship = null;
            v.TbClinic = null;
            v.TbNumber = null;
            v.TbOutcome = 0;
            v.TbStopDt = null;
        }

        public void clearIPT(VisitModel v)
        {
            v.TBStatus = GlobalVars.TB_NAD;
            v.IPT = false;
            v.TbScreening_WtLoss = null;
            v.TbScreening_NtSweat = null;
            v.TbScreening_Fever = null;
            v.TbScreening_Cough = null;
            v.TbScreening_NoSign = null;
            v.ReferTB = null;
            v.IPTChildTBContact = null;
            v.IPT2Years = null;
            v.IPTLiverDisease = null;
            v.IPTEligible = null;
            v.IPTDecision = null;
            v.IPTStartDt = null;
            v.IPTReason = 0;
            v.IPTOutcome = 0;
            v.IPTOutcomeDt = null;
            v.TptType = 0;
        }

        public void clearArt()
        {
            ArtDrugName1 = null;
            ArtDrugName2 = null;
            ArtDrugName3 = null;
            ArtDrugName4 = null;
            ArtDrugName5 = null;

            ArtDrugDose1 = null;
            ArtDrugDose2 = null;
            ArtDrugDose3 = null;
            ArtDrugDose4 = null;
            ArtDrugDose5 = null;

            ArtDrugDispense1 = null;
            ArtDrugDispense2 = null;
            ArtDrugDispense3 = null;
            ArtDrugDispense4 = null;
            ArtDrugDispense5 = null;

            ArtDrugCount = 0;
            ArtDrugCombined = string.Empty;
            ArtDosageCombined = string.Empty;

            ArtLine = 0;
            ArtChangeType = GlobalVars.ART_PRE;
        }
        #endregion
    }
}
