using System.Collections.Generic;
using System.Windows.Controls;

namespace OpenMRSLite.Models.OpenMRS
{
    public class OpenMRSConcepts
    {
        #region Registration Obs
        public static int Obs_Enrollment_Status = 162847;
        public static int Obs_EntryPoint = 160540;
        public static int Obs_Literate = 162919;
        public static int Obs_Employed = 162920;
        public static int Obs_Hiv_RiskFactor = 160581;
        public static int Obs_Secondary_Hiv_RiskFactor = 163719;
        public static int Obs_Yes_Alcohol = 162956;
        public static int Obs_IDU_sub = 162917;
        public static int Obs_IDU_sub_Type = 162918;
        public static int Obs_IDU_Methadone_Start_Dt = 163533;
        public static int Obs_IDU_Methadone_Stop_Dt = 163534;
        public static int Obs_Monthly_Income = 159776;
        public static int Obs_Ingo_Name = 162844;

        public static int Obs_Martial_Status = 1054;
        #endregion

        #region Drug History Form
        public static int Obs_Prev_ART = 162923;
        
        public static int Obs_Prev_ART_Place = 163016;     
        public static int Obs_Prev_ART_Type = 162924;
        
        public static int Obs_Prev_ART_Exist = 5706;
        public static int Obs_Prev_ART_Regimen = 1193;
        public static int Obs_Prev_ART_Regimen_Type = 163668;
        public static int Obs_Prev_ART_Start_Date = 1190;   
        public static int Obs_Prev_ART_End_Date = 163017;
        public static int Obs_Prev_ART_Duration = 163018;
        public static int Obs_Prev_ART_Continue = 163621;        // Yes or No
        #endregion

        #region Family History Form
        public static int Obs_FH_Exist = 160593;
        public static int Obs_FH_Name = 162926;
        public static int Obs_FH_Age = 160617;
        public static int Obs_FH_Age_Type = 1732;
        public static int Obs_FH_Age_Type_Year = 1734;
        public static int Obs_FH_Gender = 1533;
        public static int Obs_FH_Gender_M = 1534;
        public static int Obs_FH_Gender_F = 1535;
        public static int Obs_FH_HIV_Status = 1169; // Yes or No
        public static int Obs_FH_ART_Status = 162927;   // Yes or No
        public static int Obs_FH_ART_No = 1420;
        #endregion

        #region Lab History Form
        public static int Obs_LH_Group = 163693;
        public static int Obs_LH_Testing_Place = 163696;
        public static int Obs_LH_Remark = 163697;
        public static int Obs_LH_ResultDt = 163700;
        public static int Obs_LH_HIV_Virology = 163678;
        public static int Obs_LH_Immunology = 154442;
        public static int Obs_LH_Positive = 703;
        public static int Obs_LH_Negative = 664;
        public static int Obs_LH_Detected = 163756;
        public static int Obs_LH_NotDetected = 163757;
        #endregion

        #region Record Vitals Form Obs
        public static int Obs_Height = 5090;
        public static int Obs_Weight = 5089;
        #endregion

        #region Consultation Form Obs

        #endregion

        #region TB, OI, Staging Form Obs
        public static int Obs_TB_Status = 162872;   // TB Status value_coded Yes or No
        public static int Obs_Township = 163482;    // value_coded
        public static int Obs_TB_StartDt = 1113;    // value_datetime
        public static int Obs_TB_OutcomeDt = 159787;    // value_datetime
        public static int Obs_TB_Classification = 160040;   // value_coded, P | EP | Both
        public static int Obs_TB_Drug_Sensitivity = 162876; // value_coded, use dictionary
        public static int Obs_TB_Regimen = 162885;  // value_coded
        public static int Obs_TB_Number = 161654;   // value_text
        public static int Obs_TB_Clinic_Name = 162879;  // value_text
        public static int Obs_TB_Outcome = 159786;  // value_coded
        public static int Obs_MDRTB_Status = 160039;    // value_coded
        public static int Obs_WHO_Stage = 5356;     // value coded
        public static int Obs_TB_Diagnosis = 162875; // value_coded
        public static int Obs_Performance_Scale = 162886;   // value_coded
        public static int Obs_OI_Status = 162884;   // value_coded Yes or No
        public static int Obs_OI_Count = 163100;    // value_numeric        
        public static int Obs_OI_Infection = 163012;     // obs_group_id = OI grouping obs ID, value_coded = 42 for TB
        public static int Obs_OI_Infection_Other = 163728;
        public static int Obs_OI_Group = 1419;      // OI grouping
        public static int Obs_OI_TB = 42;
        public static int Obs_OI_Candidiasis = 162898;
        public static int Obs_OI_Diarrhoea = 145443;
        public static int Obs_OI_M = 1294;
        public static int Obs_OI_PCP = 162900;
        public static int Obs_OI_CMV = 142965;
        public static int Obs_OI_P = 162906;
        public static int Obs_OI_Z = 117543;
        public static int Obs_OI_H = 163732;
        public static int Obs_OI_T = 5048;
        public static int Obs_OI_MDR = 163729;
        public static int Obs_OI_PTB = 156204;
        public static int Obs_OI_HIS = 117514;
        public static int Obs_OI_OesC = 5340;
        public static int Obs_OI_PGL = 163088;
        public static int Obs_OI_PPE = 1249;
        public static int Obs_OI_S = 140;
        public static int Obs_OI_SD = 163730;
        public static int Obs_OI_W = 163731;
        //140
        public static int Obs_Adh_NumberofDoses = 1196;
        public static int Obs_Adh_NumberofDoses_Missed = 162942;
        public static int Obs_Adh_Percentage = 162945;

        // IPT & CPT
        public static int Obs_Prophylaxis_Group = 163022;
        public static int Obs_Prophylaxis_Drug = 163096;
        public static int Obs_Medication_Duration = 159368;
        public static int Obs_Medication_Dosage = 1443;
        public static int Obs_Medication_QtyPerDose = 160856;
        public static int Obs_Route_Administration = 162394;
        public static int Obs_Dose_Unit = 162384;
        public static int Obs_Medication_Frequency = 160855;

        public static int Obs_TB_Screening_Liver = 6032;
        public static int Obs_TB_Screening = 159800;
        public static int Obs_TB_Screening_Wt_loss = 832;
        public static int Obs_TB_Screening_Night_Sweat = 133027;
        public static int Obs_TB_Screening_Fever = 1494;
        public static int Obs_TB_Screening_Cough = 159799;
        public static int Obs_TB_Screening_None = 1107;
        public static int Obs_TB_Screening_TB_Refer = 163613;
        public static int Obs_TB_Screening_TB_Contacts = 162310;
        public static int Obs_IPT_Start_Dt = 162320;    
        public static int Obs_IPT_Evaluated = 162275;
        public static int Obs_IPT_Eligibility = 163626;
        public static int Obs_IPT_Decision = 163614;
        public static int Obs_IPT_Decision_No = 163616;     // get from dictionary
        public static int Obs_IPT_Outcome = 163622;
        public static int Obs_3HP_Outcome = 163745;
        public static int Obs_IPT_Outcome_Dt = 163627;
        public static int Obs_TPT_Type = 163744;
        public static int Obs_3HP_Type = 163746;
        public static int Obs_IPT_Type = 1758;

        #endregion

        #region End of Followup
        public static int Obs_EOF_LastVisit = 162850;
        public static int Obs_EOF_Reason = 161555;
        public static int Obs_EOF_Reason_LFU = 5240;
        public static int Obs_EOF_Reason_Death = 160034;
        public static int Obs_EOF_Reason_Transfer_Out = 159492;

        public static int Obs_EOF_Death_Date = 1543;
        public static int Obs_EOF_TOUT_Clinic = 159495;
        public static int Obs_EOF_TOUT_Date = 160649;
        #endregion

        #region Lab Order
        public static int Obs_Lab_Order = 1283;     // Lab order
        public static int Obs_Lab_ALT = 654;
        public static int Obs_Lab_AST = 653;
        public static int Obs_Lab_CD4 = 5497;
        public static int Obs_Lab_CR = 790;
        public static int Obs_Lab_Hb = 21;
        public static int Obs_Lab_VL = 856;
        public static int Obs_Lab_HBV = 159430;
        public static int Obs_Lab_HCV = 161471;
        public static int Obs_Lab_REACTIVE = 163651;
        public static int Obs_Lab_NON_REACTIVE = 163652;
        public static int Obs_Lab_PLATELETS = 729;
        public static int Obs_Lab_CXR = 12;
        public static int Obs_Lab_RBS = 887;
        public static int Obs_Lab_GENEXPERT = 112352;
        public static int Obs_Lab_SPUTUM = 307;
        #endregion

        #region ART Drug
        public static int Obs_Stop_ART = 1252;
        public static int Obs_ART_First_Line = 163502;
        public static int Obs_ART_Second_Line = 163493;
        public static int Obs_ART_Third_Line = 163660;
        #endregion

        #region Next Visit Date
        public static int Obs_Next_Visit_Dt = 5096;
        #endregion

        #region Registration Values
        public static int OV_Yes = 1065;
        public static int OV_No = 1066;
        public static int OV_Other = 5622;

        public static int OV_Enrollment_TB_Tx = 162845;
        public static int OV_Enrollment_HIV_Expose_Infant = 162848;
        public static int OV_Enrollment_Pregnancy = 162846;
        public static int OV_Enrollment_Postpartum = 1180;

        public static int OV_Entry_VCT = 160539;
        public static int OV_Entry_PMTCT = 160538;
        public static int OV_Entry_STI = 160546;
        public static int OV_Entry_TB = 160541;
        public static int OV_Entry_Outpatient = 160542;
        public static int OV_Entry_Inpatient = 162869;
        public static int OV_Entry_NGO = 162867;
        public static int OV_Entry_SelfReferred = 160551;
        public static int OV_Entry_DrugTxUnit = 162868;
        public static int OV_Entry_TransferPreArt = 162870;
        public static int OV_Entry_TrasnferOnArt = 162871;
        public static int OV_Entry_Private = 163057;

        public static int OV_IDU_Methadone = 79661;
        public static int OV_IDU_Buprenophine = 72510;
        #endregion

        #region HCV History
        public const int Obs_HepC_Enroll_Type = 163829;
        public const int Obs_HepC_Enroll_Co = 163830;
        public const int Obs_HepC_Enroll_Mono = 163831;

        public const int Obs_HepC_RiskFactor = 163791;
        public const int Obs_HepC_KeyPopulation = 163792;
        public const int Obs_HepC_Comorbidity = 163046;
        public const int Obs_HepC_Comorbidity_Other = 163785;

        // serology (each test is an obs group; test date / date-received / remark are shared)
        public const int Obs_HepC_TestDate = 163753;
        public const int Obs_HepC_ResultDate = 163700;
        public const int Obs_HepC_Remark = 163755;
        public const int Obs_HepC_AntiHcv_Group = 163749;
        public const int Obs_HepC_AntiHcv_Result = 163754;

        public const int Obs_HepC_HcvRna_Group = 163750;
        public const int Obs_HepC_HcvRna_Result = 163758;
        public const int Obs_HepC_Genotype_Group = 163751;
        public const int Obs_HepC_Genotype_Result = 163759;
        public const int Obs_HepC_HbsAg_Group = 163752;
        public const int Obs_HepC_HbsAg_Result = 161472;
        public const int Obs_HepC_HBV_Vaccination = 163760;

        // treatment assessment
        public const int Obs_HepC_AST = 163813;
        public const int Obs_HepC_Platelet = 163814;
        public const int Obs_HepC_ApriScore = 163764;
        public const int Obs_HepC_CirrhosisStatus = 163765;
        public const int Obs_HepC_HepatocellularStatus = 163769;
        public const int Obs_HepC_TreatEligibility = 163770;
        public const int Obs_HepC_TB_Status = 163821;
        public const int Obs_HepC_TB_Infection = 163822;

        // previous treatment history  (obs group 163786)
        public const int Obs_HepC_PrevTreat_Group = 163786;
        public const int Obs_HepC_PreTreatStatus = 163775;
        public const int Obs_HepC_Regimen = 163673;
        public const int Obs_HepC_Dosage = 163779;
        public const int Obs_HepC_TreatOutcome = 163676;

        // treatment initiation  (obs group 163787)
        public const int Obs_HepC_TreatInit_Group = 163787;
        public const int Obs_HepC_TreatInitDate = 163674;
        public const int Obs_HepC_InitDuration = 163675;

        // hcv treatment outcome  (obs group 163788)
        public const int Obs_HepC_TreatOutcome_Group = 163788;
        public const int Obs_HepC_TreatCompDate = 163789;
        public const int Obs_HepC_VLTest = 163780;
        public const int Obs_HepC_TreatOutDate = 163677;
        public const int Obs_HepC_SideEffect = 163790;

        // Risk Factor
        public const int OV_HepC_RF_BloodTransfusion = 1063;
        public const int OV_HepC_RF_RenalDialysis = 163793;
        public const int OV_HepC_RF_Surgery = 163794;
        public const int OV_HepC_RF_DentalTreatment = 163795;
        public const int OV_HepC_RF_Tattooing = 163796;
        public const int OV_HepC_RF_IDU = 162915;
        public const int OV_HepC_RF_UnsafeSex = 163797;
        public const int OV_HepC_RF_FamilyInfection = 163798;
        public const int OV_HepC_RF_Unknown = 1067;

        // Key population
        public const int OV_HepC_KP_MSM = 160578;
        public const int OV_HepC_KP_SW = 160579;
        public const int OV_HepC_KP_HCW = 163799;
        public const int OV_HepC_KP_PWID = 162915;
        public const int OV_HepC_KP_PLHIV = 163800;
        // Comorbidities
        public const int OV_HepC_Como_Nil = 163801;
        public const int OV_HepC_Como_Diabetes = 142474;
        public const int OV_HepC_Como_Alcoholism = 154934;
        public const int OV_HepC_Como_MentalHealth = 134337;
        public const int OV_HepC_Como_NASH = 115215;
        public const int OV_HepC_Como_Cancer = 163802;
        public const int OV_HepC_Como_Autoimmune = 163803;
        public const int OV_HepC_Como_Hypertension = 163038;
        public const int OV_HepC_Como_CKD = 163723;
        public const int OV_HepC_Como_Other = 163721;
        // HBV vaccination
        public const int OV_HepC_Vacc_Completed = 163761;
        public const int OV_HepC_Vacc_Incomplete = 163762;
        public const int OV_HepC_Vacc_Never = 163763;
        // Side effects
        public const int OV_HepC_SE_Fatigue = 140501;
        public const int OV_HepC_SE_Headache = 139084;
        public const int OV_HepC_SE_Nausea = 5978;
        public const int OV_HepC_SE_Diarrhoea = 126626;
        public const int OV_HepC_SE_PoorAppetite = 6031;
        public const int OV_HepC_SE_Pruritus = 879;
        public const int OV_HepC_SE_Rash = 1471;
        public const int OV_HepC_SE_Insomnia = 116743;
        public const int OV_HepC_SE_MusclePain = 133632;

        public static Dictionary<int, int> HepCAntiHcvConceptDict = new Dictionary<int, int> {
            {1, Obs_LH_Positive},
            {2, Obs_LH_Negative},
            {3, OV_HepC_RF_Unknown}
        };

        public static Dictionary<int, int> HepCHcvRnaConceptDict = new Dictionary<int, int> {
            {1, Obs_LH_Detected},
            {2, Obs_LH_NotDetected},
            {3, OV_HepC_RF_Unknown}
        };

        public static Dictionary<int, int> HepCVlTestConceptDict = new Dictionary<int, int> {
            {1, Obs_LH_Detected}, // Detected
            {2, Obs_LH_NotDetected}, // Not Detected
            {3, OV_HepC_RF_Unknown},   // Unknown
        };

        public static Dictionary<int, int> HepCHbsAgConceptDict = new Dictionary<int, int> {
            {1, Obs_LH_Positive},
            {2, Obs_LH_Negative},
            {3, OV_HepC_RF_Unknown}
        };

        public static Dictionary<int, int> HepCCirrConceptDict = new Dictionary<int, int> {
            {1, 163766}, // No Cirrhosis
            {2, 163767}, // Compensated Cirrhosis
            {3, 163768}, // Decompensated Cirrhosis
            {4, OV_HepC_RF_Unknown},
        };

        public static Dictionary<int, int> HepCHepaConceptDict = new Dictionary<int, int> {
            {1, OV_Yes},
            {2, OV_No},
            {3, 152453},
            {4, OV_HepC_RF_Unknown},
        };

        public static Dictionary<int, int> HepCTreatEligConceptDict = new Dictionary<int, int> {
            {1, 163771}, // Eligible for treatment
            {2, 163772}, // Not eligible for treatment
            {3, 163773}, // On waiting list
            {4, 163774}, // Refer to specialist
        };

        public static Dictionary<int, int> HepCPreTreatStatusConceptDict = new Dictionary<int, int> {
            {1, 163776}, // Naive
            {2, 163777}, // Experienced (DAA based)
            {3, 163778}, // Experienced (Peg. INF based)
            {4, OV_HepC_RF_Unknown},
        };

        // used for BOTH PreTreatoutcome and TreatOutcome (same option list)
        public static Dictionary<int, int> HepCTreatOutcomeConceptDict = new Dictionary<int, int> {
            {1, 163689}, // SVR Achieved
            {2, 163690}, // Did Not Achieve SVR
            {3, 163781}, // Treatment Defaulter
            {4, 159836}, // Treatment Discontinued
            {5, 163782}, // Treatment Completed and SVR Not Done
            {6, 163783}, // Death Attributable to HCV
            {7, 163784}, // Death Attributable to other causes
        };

        public static Dictionary<int, string> HepCRegimenConceptDict = new Dictionary<int, string>
        {
            {1, "DCV/SOF" }, {2, "LDV/SOF" }, {3, "DCV/SOF + RBV" },
            {4, "LDV/SOF + RBV" }, {5, "VEL/SOF" }, {6, "Others" }
        };

        public static Dictionary<int, string> HepCDosageConceptDict = new Dictionary<int, string>
        {
            {1, "400mg+30mg" },{2, "400mg+60mg"},{3,"400mg+90mg"},{9,"400mg+100mg" }, {15, "Other" },
        };
        public static Dictionary<int, string> HepCDurationConceptDict = new Dictionary<int, string>
        {
            {1, "12 week" }, {2, "24 week" },
        };
        #endregion
    }
}
