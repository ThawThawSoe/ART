using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using OpenMRSLite.Models.Local;
using OpenMRSLite.Models.OpenMRS;

namespace OpenMRSLite.Helpers
{
    public static class GlobalVars
    {
        public static string CurrentPatientID = "";
        public static Models.Local.PatientModel CurrentPatient = null;
        public static int EnrollmentStatusOther = 5;
        public static int MartialStatusSingle = 1;
        public static string AppVersion = "";
        public static string AppBuild = "";
        public static UserModel CurrentUser = null;

        public static string SiteName = "SITE_NAME";
        public static string SiteCode = "SITE_CODE";
        public static string MultipleSite = "MULTI_SITE";
        public static string DBID = "DB_ID";

        public static int UserID = 1;
        public static int ProvierID = 4;
        public static string Urgency = "ROUTINE";

        public const string TLE = "TDF/3TC/EFV";

        public static string FirstLineART = "First line Anti-retoviral drugs";
        public static string SecondLineART = "Second line ART";
        public static string ThirdLineART = "Third Line Drug";

        public static string PsiARTStatus_Original = "treatment start on original 1st line regimen";
        public static string PsiARTStatus_OriginalSameDt = "treatment start on original 1st line regimen same date";
        public static string PsiARTStatus_Substitute = "treatment substitution to 1st line regimen";
        public static string PsiARTStatus_Swithch = "treatment switch to 2nd line regimen";
        public static string PsiARTStatus_RestartOriginal = "restart treatment start on original 1st line regimen";
        public static string PsiARTStatus_RestartSubstitute = "restart treatment substitution to 1st line regimen";
        public static string PsiARTStatus_RestartSwitch = "restart treatment on 2nd line regimen";
        public static string PsiARTStatus_Outcome = "patient outcome";

        public const string START = "Start";
        public const string SUBSTITUTE = "Substitute";
        public const string SWITCH = "Switch";
        public const string STOP = "Stop";
        public const string CONTINUE = "Continue";

        public static int EOF_Death = 1;
        public static int EOF_LFU = 2;
        public static int EOF_TransferOut = 3;
        public static int EOF_COD_UNKNOWN = 1067;

        public static int WAITING_COUNT = -168; // count base on visit date
        public static int LFU_COUNT = 85;
        public static int TRANSFER_IN_ART = 13;
        public static int EARLIER_LIFE_LONG_ART = 2;

        public const int STATUS_UNKNOWN = 0;
        public const int STATUS_REGULAR = 4;
        public const int STATUS_MISSING = 5;
        public const int STATUS_LFU = 2;
        public const int STATUS_TOUT = 3;
        public const int STATUS_DEATH = 1;

        // Constants
        public static int ART_HISTORY_FORM = 35;
        public static int HIV_ENROLLMENT_EN = 7;
        public static int YES = 1065;
        public static int NO = 1066;
        public static int CTX = 105281;
        public static int IPT = 78280;

        public static List<int> ART_HISTORY_CONCEPTS = new List<int> { OpenMRSConcepts.Obs_Prev_ART_Regimen, OpenMRSConcepts.Obs_Prev_ART_Regimen_Type, OpenMRSConcepts.Obs_Prev_ART_Place, OpenMRSConcepts.Obs_Prev_ART_Start_Date, OpenMRSConcepts.Obs_Prev_ART_End_Date };

        public const int EXCEL_ADULT = 1;
        public const int EXCEL_PAEDIATRIC = 2;
        public const int HISTORY = 3;
        public const int LAB = 4;
        public const int OI = 5;
        public const int RELATIVE = 6;
        public const int TREATMENT = 7;
        public const int VISIT = 8;

        public const int STD_PATIENT = 1;
        public const int STD_FAMILY = 2;
        public const int STD_ART_HISTORY = 3;
        public const int STD_VISITS = 4;

        public static int ART_PRE = 1;
        public static int ART_Tx = 2;
        public static int ART_SUB = 3;
        public static int ART_SWITCH = 4;
        public static int ART_STOP = 5;
        public static int ART_RESTART = 6;
        public static int ART_RESTART_SUB = 7;
        public static int ART_RESTART_SWITCH = 8;

        public static int TB_NoTB = 1;
        public static int TB_TB = 2;
        public static int TB_NAD = 3;

        public static int TPT_IPT = 1;
        public static int TPT_3HP = 2;

        public const string NEW = "New";
        public const string TRANSFER_IN = "Transfer in";
        public const string TRANSFER_OUT = "Transfer out";
        public const string EXPIRED = "Expired";
        public const string STOPPED = "Stopped";
        public const string STILL_ON_TREATMENT = "Still on Treatment";
        public const string LFU = "LFU";
        public const string UNKNOWN = "Unknown";

        public const int PRE_ART_TIN = 12;
        public const int ART_TIN = 13;
        public const int UNDETECTED = 40;

        public const string AD_80 = "<80%";
        public const string AD_8095 = "80-95%";
        public const string AD_95 = ">95%";


        public static bool AutoLfuFlag = true;


        #region OpenMRS Lite Dictionary
        public static Dictionary<string, List<String>> Townships = new Dictionary<string, List<string>>();
        public static Dictionary<string, string> RegionByTownship = new Dictionary<string, string>();
        public static Dictionary<string, int> IngoDict = new Dictionary<string, int>();
        public static Dictionary<int, string> RevIngoDict = new Dictionary<int, string>();
        public static Dictionary<int, string> EntryPointsDict = new Dictionary<int, string>();
        public static Dictionary<int, string> EnrollmentDict = new Dictionary<int, string>();
        public static Dictionary<int, string> RiskFactorDict = new Dictionary<int, string>();
        public static Dictionary<int, string> MaritalDict = new Dictionary<int, string>();
        public static Dictionary<int, string> RelationshipDict = new Dictionary<int, string>();
        public static Dictionary<int, string> Alcoholism = new Dictionary<int, string>();
        public static Dictionary<int, string> SubType = new Dictionary<int, string>();
        public static Dictionary<int, string> FamilyPlanningDict = new Dictionary<int, string>();
        public static Dictionary<int, string> TbAssessmentDict = new Dictionary<int, string>();
        public static Dictionary<int, string> TbClassificationDict = new Dictionary<int, string>();
        public static Dictionary<int, string> TbDiagnosisDict = new Dictionary<int, string>();
        public static Dictionary<int, string> TbDrugSensitivityDict = new Dictionary<int, string>();
        public static Dictionary<int, string> TbRegimenDict = new Dictionary<int, string>();
        public static Dictionary<int, string> TbOutcomeDict = new Dictionary<int, string>();
        public static Dictionary<int, string> IptNoDict = new Dictionary<int, string>();
        public static Dictionary<int, string> IptOutcomeDict = new Dictionary<int, string>();
        public static Dictionary<int, string> ThreeHpOutcomeDict = new Dictionary<int, string>();
        public static Dictionary<int, string> TptTypeDict = new Dictionary<int, string>();
        public static Dictionary<int, string> PrevArtTypeDict = new Dictionary<int, string>();
        public static Dictionary<int, string> PrevArtPlaceDict = new Dictionary<int, string>();
        public static Dictionary<int, string> OutcomeTypeDict = new Dictionary<int, string>();
        public static Dictionary<int, string> ArtTypeDict = new Dictionary<int, string>();
        public static Dictionary<int, string> ArtLineDict = new Dictionary<int, string>();
        public static Dictionary<int, string> ArtSubReasonDict = new Dictionary<int, string>();
        public static Dictionary<int, string> ArtSwitchReasonDict = new Dictionary<int, string>();
        public static Dictionary<int, string> ArtStopReasonDict = new Dictionary<int, string>();

        public static Dictionary<int, string> TransferInTypeDict = new Dictionary<int, string>();
        public static Dictionary<int, string> labTruenetDict = new Dictionary<int, string>();
        public static Dictionary<int, string> labResultDefault = new Dictionary<int, string>();



        public static Dictionary<string, string> oiDcit = new Dictionary<string, string>(StringComparer.InvariantCultureIgnoreCase)
        {
            { "CMV", "Cytomegalovirus" },
            { "D", "Chronic Diarrhoea" },
            { "ETB", "Extrapulmonary Tuberculosis" },
            { "H", "Genital herpes" },
            { "HIS", "Histoplasmosis" },
            { "PTB", "Pulmonary Tuberculosis" },
            { "M", "Cryptococcal meningitis" },
            { "OC", "Orophyrangeal Candidiasis" },
            { "MDRTB", "Multidrugs resistant TB" },
            { "OesC", "Oesophageal Candidiasis" },
            { "P", "Penicilliosis" },
            { "PCP", "Pneumocystis jerovici pneumonia" },
            { "PGL", "Persistent Generalized Lymphadenopathy" },
            { "PPE", "Pruritic papular eruptions" },
            { "S", "Scabies" },
            { "SD", "Seborrhoeic Pruritic" },
            { "T", "Toxoplasmosis" },
            { "W", "Wasting syndrome" },
            { "Z", "Herpes Zoster" },
            { "OHL", "Oral hairy leukoplakia (OHL)" },
            { "DAM", "Disseminated atypical mycobacteriosis" },
            { "Other", "Other" },
        };

        public static Dictionary<string, string> sideEffectsDict = new Dictionary<string, string>(StringComparer.InvariantCultureIgnoreCase)
        {
            { "Skin rash", "Sk" },
            { "Nausea", "Na" },
            { "Vomiting", "Vo" },
            { "Diarrhea", "Di" },
            { "Neuropathy", "Ne" },
            { "Jaundice", "Ja" },
            { "Anaemia", "An" },
            { "Fatigue", "Fa" },
            { "Headache", "Ha" },
            { "Fever", "Fe" },
            { "Hypersensitvity", "Hs" },
            { "Depression", "De" },
            { "Pancreatitis", "Pa" },
            { "Lipodyatrophy", "Li" },
            { "Drowsiness", "Ds" }
        };

        public static Dictionary<string, List<string>> LabHistoryDict = new Dictionary<string, List<string>>
        {
            { "HIV Virology", new List<string>() { "HIV DNA", "HIV RNA", "Viral Load" }},
            { "Immunology", new List<string>() { "CD4" }},
        };

        public static Dictionary<string, int> GeneXpertDict = new Dictionary<string, int>(StringComparer.InvariantCultureIgnoreCase)
        {
            { "No MTB (N)", 1301 },
            { "Invalid/No result (I)", 1302 },
            { "MTB detected(T)", 163671 },
            { "Rif resistant(RR)", 162204 },
            { "RMTB(+) (TI)", 162203 }
        };

        #endregion

        #region Reverse Dictionary
        public static Dictionary<string, int> RevEntryPointsDict = new Dictionary<string, int>();
        public static Dictionary<string, int> RevEnrollmentDict = new Dictionary<string, int>();
        public static Dictionary<string, int> RevRiskFactorDict = new Dictionary<string, int>(StringComparer.InvariantCultureIgnoreCase);
        public static Dictionary<string, int> RevMaritalDict = new Dictionary<string, int>();
        public static Dictionary<string, int> RevRelationshipDict = new Dictionary<string, int>();
        public static Dictionary<string, int> RevAlcoholism = new Dictionary<string, int>();
        public static Dictionary<string, int> RevSubType = new Dictionary<string, int>();
        public static Dictionary<string, int> RevAdherenceDict = new Dictionary<string, int>();
        public static Dictionary<string, int> RevWhoDict = new Dictionary<string, int>();
        public static Dictionary<string, int> RevFamilyPlanningDict = new Dictionary<string, int>();
        public static Dictionary<string, string> RevOiDcit = new Dictionary<string, string>(StringComparer.InvariantCultureIgnoreCase);
        public static Dictionary<string, int> RevTbAssessmentDict = new Dictionary<string, int>();
        public static Dictionary<string, int> RevTbClassificationDict = new Dictionary<string, int>();
        public static Dictionary<string, int> RevTbDiagnosisDict = new Dictionary<string, int>();
        public static Dictionary<string, int> RevTbDrugSensitivityDict = new Dictionary<string, int>();
        public static Dictionary<string, int> RevTbRegimenDict = new Dictionary<string, int>(StringComparer.InvariantCultureIgnoreCase);
        public static Dictionary<string, int> RevTbOutcomeDict = new Dictionary<string, int>(StringComparer.InvariantCultureIgnoreCase);
        public static Dictionary<string, int> RevIptNoDict = new Dictionary<string, int>(StringComparer.InvariantCultureIgnoreCase);
        public static Dictionary<string, int> RevIptOutcomeDict = new Dictionary<string, int>(StringComparer.InvariantCultureIgnoreCase);
        public static Dictionary<string, int> Rev3HpOutcomeDict = new Dictionary<string, int>(StringComparer.InvariantCultureIgnoreCase);
        public static Dictionary<string, int> RevTptTypeDict = new Dictionary<string, int>(StringComparer.InvariantCultureIgnoreCase);
        public static Dictionary<string, int> RevPrevArtTypeDict = new Dictionary<string, int>();
        public static Dictionary<string, int> RevPrevArtPlaceDict = new Dictionary<string, int>();
        public static Dictionary<int, int> RevPrevARTPlaceConceptDict = new Dictionary<int, int>();
        public static Dictionary<string, int> RevOutcomeTypeDict = new Dictionary<string, int>(StringComparer.InvariantCultureIgnoreCase);
        public static Dictionary<string, int> RevArtTypeDict = new Dictionary<string, int>();
        public static Dictionary<string, int> RevArtLineDict = new Dictionary<string, int>();
        public static Dictionary<int, int> RevArtLineConceptDict = new Dictionary<int, int>();
        public static Dictionary<string, int> RevArtSubReasonDict = new Dictionary<string, int>();
        public static Dictionary<string, int> RevArtSwitchReasonDict = new Dictionary<string, int>();
        public static Dictionary<string, int> RevArtStopReasonDict = new Dictionary<string, int>();

        public static Dictionary<int, string> RevGeneXpertDict = new Dictionary<int, string>()
        {
            { 1301 , "No MTB (N)"},
            { 1302 , "Invalid/No result (I)" },
            { 163671 , "MTB detected(T)" },
            { 162204 , "Rif resistant(RR)" },
            { 162203 , "RMTB(+) (TI)" }
        };
        #endregion

        #region OpenMRS Concept Dictionary
        public static Dictionary<int, int> EnrollmentConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> EntryPointConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> RiskFactorConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> AlcoholismConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> PrevARTTypeConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> PrevARTPlaceConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> MaritalConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> RelationshipConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> FamilyHivStatusConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> TbClassificationConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> TbDiagnosisConcept = new Dictionary<int, int>();
        public static Dictionary<int, int> TbDrugSensitivityConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> TbRegimenConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> TbOutcomeConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> IptNoConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> IptYesConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> Three3HPYesConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> WhoStagingConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> PerformanceConceptDict = new Dictionary<int, int>();
        public static Dictionary<string, int> ArtSideEffectsConceptDict = new Dictionary<string, int>();
        public static Dictionary<int, int> ArtSubConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> ArtSwitchConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> ArtStopConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> FPConceptDict = new Dictionary<int, int>();
        public static Dictionary<string, int> TownshipsConceptDict = new Dictionary<string, int>();
        public static Dictionary<string, int> LabHistoryConceptDict = new Dictionary<string, int>();
        public static Dictionary<int, int> Anti_HCV_ResultConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> HCV_RNA_ResultConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> CirrStatusConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> HepaStatusConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> TreatEligConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> PreTreatmentStatusConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> PreTreatoutcomeConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> TreatOutcomeConceptDict = new Dictionary<int, int>();
        public static Dictionary<int, int> HCV_VL_TestConceptDict = new Dictionary<int, int>();
        #endregion

        #region PSI to Lite
        public static Dictionary<string, int> PsiRiskFactorDict = new Dictionary<string, int>();
        public static Dictionary<string, int> PsiTinClinicDict = new Dictionary<string, int>();
        public static Dictionary<string, int> PsiEntryPointDict = new Dictionary<string, int>();
        public static Dictionary<string, int> PsiArtStatus = new Dictionary<string, int>();
        public static Dictionary<string, int> PsiPatientOutcomes = new Dictionary<string, int>();
        public static Dictionary<string, int> PsiTBRegimen = new Dictionary<string, int>(StringComparer.InvariantCultureIgnoreCase);
        public static Dictionary<string, int> PsiLabDic = new Dictionary<string, int>();
        public static Dictionary<string, int> PsiVLReason = new Dictionary<string, int>();
        public static Dictionary<string, int> PsiSpecimenType = new Dictionary<string, int>(StringComparer.InvariantCultureIgnoreCase);
        public static Dictionary<string, int> PsiWhoDict = new Dictionary<string, int>();
        public static Dictionary<string, int> PsiTbOutcomeDict = new Dictionary<string, int>();
        public static Dictionary<string, int> PsiGeneXpert = new Dictionary<string, int>();

        public static Dictionary<int, string> PsiRevRiskFactorDict = new Dictionary<int, string>();
        public static Dictionary<int, string> PsiRevWhoDict = new Dictionary<int, string>();
        public static Dictionary<int, string> PsiRevTbOutcomeDict = new Dictionary<int, string>();
        public static Dictionary<int, string> PsiRevVLReason = new Dictionary<int, string>();
        public static Dictionary<int, string> PsiRevTPTEvalution = new Dictionary<int, string>();
        public static Dictionary<int, string> PsiRevGeneXpert = new Dictionary<int, string>();

        public const string PSI_TB_NOSIGNS = "no signs";
        public const string PSI_TB_ND = "not done(ND)";
        public const string PSI_PRESUMPTIVE_TB = "presumptive TB";
        public const string PSI_TB_SCREENING = "tb screening only";
        public const string PSI_TB_RX = "TB Rx";

        public const string PSI_CD4 = "CD4 (xx)";
        public const string PSI_CR= "Cr (xx)";
        public const string PSI_HBV_NR = "HBV (NR)";
        public const string PSI_HBV_R = "HBV (R)";
        public const string PSI_HCV_NR = "HCV (NR)";
        public const string PSI_HCV_R = "HCV (R)";
        public const string PSI_RBS = "RBS (xx)";
        public const string PSI_HB = "Hb% (xx)";
        public const string PSI_ALT = "ALT (xx)";
        public const string PSI_VL = "VL(reception of result)";
        public const string PSI_VL_SPECIMEN = "VL(specimen collection)";
        
        public const string PSI_VDRL_NR = "VDRL (NR)";
        public const string PSI_VDRL_R = "VDRL (R)";

        public const string PSI_Urine_RE_abN = "Urine RE (abN)";
        public const string PSI_Urine_RE_N = "Urine RE (N)";

        public const string PSI_Sputum_N = "Sputum (-)";
        public const string PSI_Sputum_P = "Sputum (+)";

        public const string PSI_CXR_EPTB = "CXR (EPTB)";
        public const string PSI_CXR_PTB = "CXR (PTB)";
        public const string PSI_CXR_Other = "CXR (Other)";

        public const string PSI_GeneXpert_N = "Gene Xpert (N)";
        public const string PSI_GeneXpert_I = "Gene Xpert (I)";
        public const string PSI_GeneXpert_T = "Gene Xpert (T)";
        public const string PSI_GeneXpert_RR = "Gene Xpert (RR)";
        public const string PSI_GeneXpert_TI = "Gene Xpert (TI)";

        private static void loadPsiRiskFactor()
        {
            PsiRiskFactorDict.Add("1. heterosexual", 1 << 4);
            PsiRiskFactorDict.Add("5. blood transfusion", 1 << 4);
            PsiRiskFactorDict.Add("6. mother to child", 1 << 4);
            
            PsiRiskFactorDict.Add("2. men sex with men (MSM)", 1);
            PsiRiskFactorDict.Add("Trans-Gender Woman (TGW)", 1 << 1);
            PsiRiskFactorDict.Add("3. sex work (SW)", 1 << 2);
            PsiRiskFactorDict.Add("4. injection drug use (IDU)", 1 << 3);
            PsiRiskFactorDict.Add("7. unknown", 1 << 4);
        }
        private static void loadPsiRevRiskFactor()
        {
            PsiRevRiskFactorDict.Add(1, "2. men sex with men (MSM)");
            PsiRevRiskFactorDict.Add(1 << 1, "Trans-Gender Woman (TGW)");
            PsiRevRiskFactorDict.Add(1 << 2, "3. sex work (SW)");
            PsiRevRiskFactorDict.Add(1 << 3, "4. injection drug use (IDU)");
            PsiRevRiskFactorDict.Add(1 << 4, "7. unknown");
        }
        private static void loadPsiPrevArtPlace()
        {
            PsiTinClinicDict.Add("yes(NAP)", 1); // public
            PsiTinClinicDict.Add("yes(other: private clinic, etc)", 2); // private
            PsiTinClinicDict.Add("yes(TOP, SQH, QC)", 3); // INGO
            //PsiTinClinicDict.Add("yes(other: private clinic, etc)", 4);   // other
        }
        private static void loadPsiEntryPoint()
        {
            PsiEntryPointDict.Add("yes(NAP)", 5); // public
            PsiEntryPointDict.Add("yes(other: private clinic, etc)", 7); // private
            PsiEntryPointDict.Add("yes(TOP, SQH, QC)", 8); // INGO
        }
        private static void loadPsiArtStatus()
        {
            PsiArtStatus.Add(PsiARTStatus_Original, ART_Tx);
            PsiArtStatus.Add(PsiARTStatus_OriginalSameDt, ART_Tx);
            PsiArtStatus.Add(PsiARTStatus_Substitute, ART_SUB);
            PsiArtStatus.Add(PsiARTStatus_Swithch, ART_SWITCH);
            PsiArtStatus.Add(PsiARTStatus_RestartOriginal, ART_Tx);
            PsiArtStatus.Add(PsiARTStatus_RestartSubstitute, ART_SUB);
            PsiArtStatus.Add(PsiARTStatus_Outcome, 9); 
            PsiArtStatus.Add(PsiARTStatus_RestartSwitch, ART_SWITCH);

            PsiArtStatus.Add("initial ART", 0);
            PsiArtStatus.Add("non medically eligible patient", 0);
            PsiArtStatus.Add("patient on pre ART", 0);
            PsiArtStatus.Add("pre ART (medically eligible patient)", 0);
            PsiArtStatus.Add("restart patient", 0);
            PsiArtStatus.Add("medically eligible patient", 0);
        }
        private static void loadPsiPatientOutcomes()
        {
            PsiPatientOutcomes.Add("stopping ART", 5);
            PsiPatientOutcomes.Add("lost to follow-up", 2);
            PsiPatientOutcomes.Add("transferred out (NAP)", 3);
            PsiPatientOutcomes.Add("transferred out (other NGO)", 3);
            PsiPatientOutcomes.Add("transferred out (TOP, SQH, QC)", 3);
            PsiPatientOutcomes.Add("Transferred out (free program)", 3);
            PsiPatientOutcomes.Add("transferred out (other - private clinic)", 3);
            PsiPatientOutcomes.Add("death", 1);
            PsiPatientOutcomes.Add("Service confirmed Transfer Out", 3);
        }
        private static void loadPsiTbRegimen()
        {
            PsiTBRegimen.Add("IR", 1);
            PsiTBRegimen.Add("IR+", 1);
            PsiTBRegimen.Add("IR-", 1);
            PsiTBRegimen.Add("IRIP", 1);
            PsiTBRegimen.Add("IRCP", 1);
            PsiTBRegimen.Add("RRIP", 2);
            PsiTBRegimen.Add("RRCP", 2);
            PsiTBRegimen.Add("RR", 2);
            PsiTBRegimen.Add("RR+", 2);
            PsiTBRegimen.Add("Pulmonary TB", 3);
            PsiTBRegimen.Add("MDRTB", 4);
        }
        private static void loadPsiVLReason()
        {
            PsiVLReason.Add("Repeat after enhanced adherence", 163633);
            PsiVLReason.Add("Routine", 163629); //Routine
            PsiVLReason.Add("Targeted Clinical Failure", 163631);
            PsiVLReason.Add("Targeted Immunological Failure", 163632);
            PsiVLReason.Add("Others", 163634);
        }
        private static void loadPsiSpecimenType()
        {
            PsiSpecimenType.Add("DBS", 163638);
            PsiSpecimenType.Add("Plasma", 163636);
        }
        private static void loadPsiWhoDict()
        {
            PsiWhoDict.Add("I", 1);
            PsiWhoDict.Add("II", 2);
            PsiWhoDict.Add("III", 3);
            PsiWhoDict.Add("IV", 4);
        }
        private static void loadPsiRevWhoDict()
        {
            PsiRevWhoDict.Add(1, "I");
            PsiRevWhoDict.Add(2, "II");
            PsiRevWhoDict.Add(3, "III");
            PsiRevWhoDict.Add(4, "IV");
        }
        private static void loadPsiTbOutcomeDict()
        {
            PsiTbOutcomeDict.Add("Cured", 1);
            PsiTbOutcomeDict.Add("Cure", 1);
            PsiTbOutcomeDict.Add("Completed", 2);
            PsiTbOutcomeDict.Add("Treatment completed", 2);
            PsiTbOutcomeDict.Add("Treatment failure", 3);
            PsiTbOutcomeDict.Add("Died", 4);
            PsiTbOutcomeDict.Add("LTFU", 5);
            PsiTbOutcomeDict.Add("Loss to follow up", 5);
            PsiTbOutcomeDict.Add("Not evaluated", 6);
            PsiTbOutcomeDict.Add("Move to Second line drug", 7);
        }
        private static void loadPsiRevTbOutcomeDict()
        {
            PsiRevTbOutcomeDict.Add(1, "Cured");
            PsiRevTbOutcomeDict.Add(2, "Treatment completed");
            PsiRevTbOutcomeDict.Add(3, "Treatment failure");
            PsiRevTbOutcomeDict.Add(4, "Died");
            PsiRevTbOutcomeDict.Add(5, "Loss to follow up");
            PsiRevTbOutcomeDict.Add(6, "Not evaluated");
            PsiRevTbOutcomeDict.Add(7, "Move to Second line drug");
        }
        private static void loadPsiRevVLReason()
        {
            PsiRevVLReason.Add(163633, "Repeat after enhanced adherence");
            PsiRevVLReason.Add(163629, "Routine");
            PsiRevVLReason.Add(163631, "Targeted Clinical Failure");
            PsiRevVLReason.Add(163632, "Targeted Immunological Failure");
            PsiRevVLReason.Add(163634, "Others");
        }

        private static void loadPsiRevGeneXpert()
        {
            PsiRevGeneXpert.Add(163633, "Gene Xpert(N)");
            PsiRevGeneXpert.Add(163633, "Gene Xpert(I)");
            PsiRevGeneXpert.Add(163633, "Gene Xpert(T)");
            PsiRevGeneXpert.Add(163633, "Gene Xpert(RR)");
            PsiRevGeneXpert.Add(163633, "Gene Xpert(TI)");
        }

        public const string PSI_TPTEval_ALCOHOLUSE = "Chronic liver D/s or Alcohol use";
        public const string PSI_TPTEval_CURRENT_IPT = "Current IPT";
        public const string PSI_TPTEval_CURRENT_TB = "Current TB";
        public const string PSI_TPTEval_ELIGIBLE_YES = "Eligible Yes";
        public const string PSI_TPTEval_ELIGIBLE_NO = "Eligible No";
        public const string PSI_TPTEval_NO = "No";
        public const string PSI_TPTEval_YES = "Yes";
        public const string PSI_TPTEval_SUTIABLE = "Suitable for IPT";

        public const string PSI_TPT_REASON_HEPATITS = "Active hepatits(acute & chronic)";
        public const string PSI_TPT_REASON_ActiveTB = "Active TB";
        public const string PSI_TPT_REASON_COMPLETE = "Completed IPT treatment";
        public const string PSI_TPT_REASON_CURRENTLY_IPT = "Currently Receiving IPT";
        public const string PSI_TPT_REASON_Allergy = "IPT Allergy";
        public const string PSI_TPT_REASON_OTHER = "Other Reasons";
        public const string PSI_TPT_REASON_PT_DECISION = "Patient Decision";
        public const string PSI_TPT_REASON_PT_COUNSELLING = "Patient needs additional counselling";
        public const string PSI_TPT_REASON_PT_REFUSAL = "Patient refusal";
        public const string PSI_TPT_REASON_PROVIDER_DECISION = "Provider Decision";
        public const string PSI_TPT_REASON_Peripheral = "Peripheral neuropathy";
        public const string PSI_TPT_REASON_Alcoholism = "Regular and Heavy alcoholism";
        public const string PSI_TPT_REASON_SuspectTB = "Suspected TB cases still in clinical evaluation";

        #endregion

        public static void loadInitData()
        {
            loadVersion();
            loadXML();
            loadAppSystemPropertyFile();
            loadLitePropertyFile();
            loadINGO();
            loadRevINGO();

            // Load OpenMRS Lite Dictionary
            loadEntryPoint();
            loadEnrollment();
            loadRiskFactor();
            loadAlcoholism();
            loadSubType();
            loadMaritalStatus();
            loadTransferInType();
            loadRelationship();
            loadFamilyPlanning();
            loadTbTypes();
            loadTbClassification();
            loadTbDiagnosis();
            loadTbDrugSensitivity();
            loadTbRegimen();
            loadTbOutcomes();
            loadIptNo();
            loadIptOutcome();
            load3HpOutcome();
            loadTptType();
            loadPrevArtType();
            loadPrevArtPlace();
            loadOutcomeType();
            loadArtLine();
            loadArtType();
            loadArtSubReason();
            loadArtSwitchReason();
            loadArtStopReason();

            // load Concepts
            loadEnrollmentConcept();
            loadEntryPointConcept();
            loadRiskFactorConcept();
            loadAlcoholismConcept();
            loadPrevArtPlaceConcept();
            loadRevPrevArtPlaceConcept();
            loadPrevArtTypeConcept();
            loadMaritalConcept();
            loadRelationShipConcept();
            loadFamilyHivStatusConcept();
            loadTbOutcomeConcept();
            loadTbClassificationConcept();
            loadTbDiagnosisConcept();
            loadTbDrugSensitivityConcept();
            loadTbRegimenConcept();
            loadIptNoConcept();
            loadIptYesConcept();
            load3HPYesConcept();
            loadWhoStagingConcept();
            loadPerformanceConcept();
            loadArtSideEffectsConcept();
            loadArtSubConcept();
            loadArtSwitchConcept();
            loadArtStopConcept();
            loadFPConcept();
            loadTownshipConcept();
            loadLabHistoryConcept();
            loadAnti_HCV_ResultConcept();
            loadHCV_RNA_ResultConcept();
            loadCirrStatusConcept();
            loadHepaStatusConcept();
            loadTreatEligConcept();
            loadPreTreatmentStatusConcept();            
            loadPreTreatoutcomeConcept();
            loadTreatoutcomeConcept();
            loadHCV_VL_TestConcept();



            //psi dic
            loadPsiRiskFactor();
            loadPsiPrevArtPlace();
            loadPsiEntryPoint();
            loadPsiArtStatus();
            loadPsiPatientOutcomes();
            loadPsiTbRegimen();
            loadPsiVLReason();
            loadPsiSpecimenType();
            loadPsiWhoDict();
            loadPsiTbOutcomeDict();

            //psi rev dic
            loadPsiRevRiskFactor();
            loadPsiRevWhoDict();
            loadPsiRevTbOutcomeDict();
            loadPsiRevVLReason();

            //lab result
            loadLabTruenet();
            loadLabResultDefault();
        }

        public static void loadRevDicts()
        {
            // Load Reverse Dictionary
            loadRevEntryPoint();
            loadRevEnrollment();
            loadRevRiskFactor();
            loadRevAlcoholism();
            loadRevSubType();
            loadRevMaritalStatus();
            loadRevRelationship();
            loadRevAdherenceDict();
            loadRevWhoDict();
            loadRevFamilyPlanning();
            loadRevTbTypes();
            loadRevTbClassification();
            loadRevTbDiagnosis();
            loadRevTbDrugSensitivity();
            loadRevTbRegimen();
            loadRevTbOutcomes();
            loadRevIptNo();
            loadRevIptOutcome();
            loadRev3HpOutcome();
            loadRevPrevArtType();
            loadRevPrevArtPlace();
            loadRevOutcomeType();
            loadRevArtLine();
            loadRevArtLineConcept();
            loadRevArtType();
            loadRevArtSubReason();
            loadRevArtSwitchReason();
            loadRevArtStopReason();
            loadRevOiDict();
        }
        private static void loadVersion()
        {
            // load version name
            System.Reflection.Assembly asm = System.Reflection.Assembly.GetExecutingAssembly();
            
            FileVersionInfo fvi = FileVersionInfo.GetVersionInfo(asm.Location);
            AppVersion = fvi.FileVersion;
            AppBuild = asm.GetName().Version.ToString().Replace(".", "");
        }
        private static void loadXML()
        {
            XmlDocument doc = new XmlDocument();
            doc.Load("myanmaraddresshierarchy.xml");

            foreach (XmlNode node in doc.DocumentElement.ChildNodes)
            {
                if (node.Name == "country")
                {
                    foreach(XmlNode stateNode in node.ChildNodes)
                    {
                        List<string> towns = new List<string>();
                        var state = stateNode.Attributes["name"].Value;
                        foreach (XmlNode townshipNode in stateNode.ChildNodes)
                        {
                            towns.Add(townshipNode.Attributes["name"].Value);
                            RegionByTownship[townshipNode.Attributes["name"].Value] = state;
                        }
                        Townships.Add(state, towns);
                    }
                }
            }
        }
        public static void loadLitePropertyFile()
        {
            XmlDocument doc = new XmlDocument();
            doc.Load("HealthCare_Properties.xml");

            if (doc.DocumentElement.Name == "auto-lfu")
            {
                if(doc.DocumentElement.InnerText == "false") AutoLfuFlag = false;
            }
        }

        public static void loadAppSystemPropertyFile()
        {
            XmlDocument doc = new XmlDocument();
            doc.Load("AppSystem_Properties.xml");

            if (doc.DocumentElement.Name == "properties")
            {
                foreach (XmlNode artNode in doc.DocumentElement.ChildNodes)
                {
                    if (artNode.Name == "site-name")
                    {
                        SiteName = artNode.InnerText;                        
                    }

                    if (artNode.Name == "DB-ID")
                    {
                        DBID = artNode.InnerText;
                    }
                }
            }
        }

        #region UI Dictionary
        private static void loadINGO()
        {
            IngoDict.Add("The Union", 162851);
            IngoDict.Add("AFXB", 162852);
            IngoDict.Add("AHRN", 162853);
            IngoDict.Add("Alliance", 162854);
            IngoDict.Add("AMI", 162855);
            IngoDict.Add("CONSORTIUM", 162856);
            IngoDict.Add("IOM", 162857);
            IngoDict.Add("LPK", 163740);
            IngoDict.Add("MALTESER", 162858);
            IngoDict.Add("MAM", 163737);
            IngoDict.Add("MANA", 163742);
            IngoDict.Add("MDM", 162859);
            IngoDict.Add("MPG", 163738);
            IngoDict.Add("MSI", 162860);
            IngoDict.Add("MSF CH", 162861);
            IngoDict.Add("MSF HOLLAND", 162862);
            IngoDict.Add("MSF LASHIO", 163823);
            IngoDict.Add("PGK", 162863);
            IngoDict.Add("PPPH", 162864);
            IngoDict.Add("PSI", 162865);
            IngoDict.Add("PUI", 163739);
            IngoDict.Add("SARA", 163743);
            IngoDict.Add("Save The Children", 162866);
            IngoDict.Add("SUN", 163741);
            IngoDict.Add("Other", 5622);
        }
        private static void loadRevINGO()
        {
            RevIngoDict.Add(162851, "The Union");
            RevIngoDict.Add(162852, "AFXB");
            RevIngoDict.Add(162853, "AHRN");
            RevIngoDict.Add(162854, "Alliance");
            RevIngoDict.Add(162855, "AMI");
            RevIngoDict.Add(162856, "CONSORTIUM");
            RevIngoDict.Add(162857, "IOM");
            RevIngoDict.Add(163740, "LPK");
            RevIngoDict.Add(162858, "MALTESER");
            RevIngoDict.Add(163737, "MAM");
            RevIngoDict.Add(163742, "MANA");
            RevIngoDict.Add(162859, "MDM");
            RevIngoDict.Add(163738, "MPG");
            RevIngoDict.Add(162860, "MSI");
            RevIngoDict.Add(162861, "MSF CH"); 
            RevIngoDict.Add(162862, "MSF HOLLAND");
            RevIngoDict.Add(163823, "MSF LASHIO");
            RevIngoDict.Add(162863, "PGK");
            RevIngoDict.Add(162864, "PPPH");
            RevIngoDict.Add(162865, "PSI");
            RevIngoDict.Add(163739, "PUI");
            RevIngoDict.Add(163743, "SARA");
            RevIngoDict.Add(162866, "Save The Children");
            RevIngoDict.Add(163741, "SUN");
            RevIngoDict.Add(5622, "Other");
        }
        private static void loadEntryPoint()
        {
            EntryPointsDict.Add(1, "VCT");
            EntryPointsDict.Add(2, "PMTCT");
            EntryPointsDict.Add(3, "STI");
            EntryPointsDict.Add(4, "TB");
            EntryPointsDict.Add(5, "Outpatient");
            EntryPointsDict.Add(6, "Inpatient");
            EntryPointsDict.Add(7, "Private");
            EntryPointsDict.Add(8, "NGO");
            EntryPointsDict.Add(9, "Self referred");
            EntryPointsDict.Add(10, "Drug treatment unit");
            EntryPointsDict.Add(11, "Others");
            EntryPointsDict.Add(12, "Transfer in Pre ART from another clinic");
            EntryPointsDict.Add(13, "Transfer in ART from another clinic");
        }

        private static void loadTransferInType()
        {
            TransferInTypeDict.Add(1, "Internal");
            TransferInTypeDict.Add(2, "External");
        }
        private static void loadEnrollment()
        {
            EnrollmentDict.Add(1, "HIV exposed Infant");
            EnrollmentDict.Add(2, "TB Treatment");
            EnrollmentDict.Add(3, "Pregnancy");
            EnrollmentDict.Add(4, "Postpartum");
            EnrollmentDict.Add(5, "Other");
        }
        private static void loadRiskFactor()
        {
            RiskFactorDict.Add(1 << 3, "Injection drug use (IDU)");
            RiskFactorDict.Add(1, "Men sex with men (MSM)");
            RiskFactorDict.Add(1 << 5, "Partner of PLHIV");
            RiskFactorDict.Add(1 << 2, "Sex work (SW)");
            RiskFactorDict.Add(1 << 1, "Trans-Gender Woman (TGW)");
            RiskFactorDict.Add(1 << 4, "Others");
        }
        private static void loadAlcoholism()
        {
            Alcoholism.Add(1, "Habitual");
            Alcoholism.Add(2, "Social");
            Alcoholism.Add(3, "Never");
        }
        private static void loadSubType()
        {
            SubType.Add(1, "Methadone");
            SubType.Add(2, "Buprenorphine");
            SubType.Add(3, "Other");
        }
        private static void loadMaritalStatus()
        {
            MaritalDict.Add(1, "Single");
            MaritalDict.Add(2, "Married");
            MaritalDict.Add(3, "Widowed");
            MaritalDict.Add(4, "Divorce/Separate");
            MaritalDict.Add(5, "Not applicable");
        }
        private static void loadRelationship()
        {
            RelationshipDict.Add(1, "Spouse, first marriage");
            RelationshipDict.Add(2, "Spouse, second marriage");
            RelationshipDict.Add(3, "Spouse, third marriage");
            RelationshipDict.Add(4, "Child");
        }
        private static void loadFamilyPlanning()
        {
            FamilyPlanningDict.Add(1, "condoms");
            FamilyPlanningDict.Add(2, "oral contracept pills");
            FamilyPlanningDict.Add(3, "injectable/implantable hormones");
            FamilyPlanningDict.Add(4, "diaphram/cervical cap");
            FamilyPlanningDict.Add(5, "intrauterine device");
            FamilyPlanningDict.Add(6, "vasectomy/tubal ligation/hysterectomy");
        }
        private static void loadTbTypes()
        {
            TbAssessmentDict.Add(1, "No TB");
            TbAssessmentDict.Add(2, "TB");
            TbAssessmentDict.Add(3, "Not Done");
        }
        private static void loadTbClassification()
        {
            TbClassificationDict.Add(1, "Pulmonary TB");
            TbClassificationDict.Add(2, "Extra-Pulmonary TB");
            TbClassificationDict.Add(3, "Both");
        }
        private static void loadTbDiagnosis()
        {
            TbDiagnosisDict.Add(1, "Bacteriologically");
            TbDiagnosisDict.Add(2, "Clinically");
        }
        private static void loadTbDrugSensitivity()
        {
            TbDrugSensitivityDict.Add(1, "Sensitive");
            TbDrugSensitivityDict.Add(2, "Drug Resistant");
        }
        private static void loadTbRegimen()
        {
            TbRegimenDict.Add(1, "Initial Regimen");
            TbRegimenDict.Add(2, "Retreatment");
            TbRegimenDict.Add(3, "Child hood");
            TbRegimenDict.Add(4, "Second Line Drug");
        }
        private static void loadTbOutcomes()
        {
            TbOutcomeDict.Add(1, "Cure");
            TbOutcomeDict.Add(2, "Treatment completed");
            TbOutcomeDict.Add(3, "Treatment failure");
            TbOutcomeDict.Add(4, "Died");
            TbOutcomeDict.Add(5, "Loss to follow up");
            TbOutcomeDict.Add(6, "Not evaluated");
            TbOutcomeDict.Add(7, "Move to Second line drug");
            // new
            TbOutcomeDict.Add(8, "Still On Treatment");
        }
        private static void loadIptNo()
        {
            IptNoDict.Add(1, "Patient Decision");
            IptNoDict.Add(2, "Provider Decision");
            IptNoDict.Add(3, "Other");
        }
        private static void loadIptOutcome()
        {
            IptOutcomeDict.Add(0, "");
            IptOutcomeDict.Add(1, "Ongoing");
            IptOutcomeDict.Add(2, "Complete");
            IptOutcomeDict.Add(3, "Incomplete");
            IptOutcomeDict.Add(4, "Stopped");
            // new
            IptOutcomeDict.Add(5, "TB disease");
            IptOutcomeDict.Add(6, "Transfer Out");
        }

        private static void load3HpOutcome()
        {
            ThreeHpOutcomeDict.Add(0, "");
            ThreeHpOutcomeDict.Add(1,"Completed");
            ThreeHpOutcomeDict.Add(2,"Stopped");
            ThreeHpOutcomeDict.Add(3,"Loss to follow up ");
            ThreeHpOutcomeDict.Add(4,"Died");
            ThreeHpOutcomeDict.Add(5,"Developed TB ");
            ThreeHpOutcomeDict.Add(6,"Not evaluated ");
        }
        private static void loadTptType()
        {
            TptTypeDict.Add(1, "IPT");
            TptTypeDict.Add(2, "3HP");
            TptTypeDict.Add(3, "3HR");
            TptTypeDict.Add(4, "4R");
            TptTypeDict.Add(5, "6H");
            TptTypeDict.Add(6, "6H+CPT+B6");
            TptTypeDict.Add(7, "6Lfx");
        }        
        private static void loadPrevArtType()
        {
            PrevArtTypeDict.Add(1, "PMTCT");
            PrevArtTypeDict.Add(2, "Earlier life-long ART");
            PrevArtTypeDict.Add(3, "PEP");
        }
        private static void loadPrevArtPlace()
        {
            PrevArtPlaceDict.Add(1, "Public");
            PrevArtPlaceDict.Add(2, "Private");
            PrevArtPlaceDict.Add(3, "INGO");
            PrevArtPlaceDict.Add(4, "Other");
        }
        private static void loadOutcomeType()
        {
            OutcomeTypeDict.Add(1, "Died");
            OutcomeTypeDict.Add(2, "Loss to follow-up");
            OutcomeTypeDict.Add(3, "Transferred out");
        }
        private static void loadArtLine()
        {
            ArtLineDict.Add(1, "First line Anti-retoviral drugs");
            ArtLineDict.Add(2, "Second line ART");
            ArtLineDict.Add(3, "Third Line Drug");
        }
        private static void loadArtType()
        {
            ArtTypeDict.Add(1, null);
            ArtTypeDict.Add(2, "Continue");
            ArtTypeDict.Add(3, "Substitute");
            ArtTypeDict.Add(4, "Switch");
            ArtTypeDict.Add(5, "Stop");
            ArtTypeDict.Add(6, "Restart");
            ArtTypeDict.Add(7, "Restart_Substitute");
            ArtTypeDict.Add(8, "Restart_Switch");
        }
        private static void loadArtSubReason()
        {
            ArtSubReasonDict.Add(1, "Toxicity");
            ArtSubReasonDict.Add(2, "Pregnancy");
            ArtSubReasonDict.Add(3, "New TB");
            ArtSubReasonDict.Add(4, "New Drug");
            ArtSubReasonDict.Add(5, "Out of Stock");
            ArtSubReasonDict.Add(6, "Others");
        }
        private static void loadArtSwitchReason()
        {
            ArtSwitchReasonDict.Add(1, "Toxicity");
            ArtSwitchReasonDict.Add(2, "Pregnancy");
            ArtSwitchReasonDict.Add(3, "New TB");
            ArtSwitchReasonDict.Add(4, "New Drug");
            ArtSwitchReasonDict.Add(5, "Out of Stock");
            ArtSwitchReasonDict.Add(6, "Failure to treatment");
            ArtSwitchReasonDict.Add(7, "Clinical");
            ArtSwitchReasonDict.Add(8, "Immunology");
            ArtSwitchReasonDict.Add(9, "Virology");
        }
        private static void loadArtStopReason()
        {
            ArtStopReasonDict.Add(1, "Toxicity");
            ArtStopReasonDict.Add(2, "Pregnancy");
            ArtStopReasonDict.Add(3, "Failure");
            ArtStopReasonDict.Add(4, "Poor Adherence");
            ArtStopReasonDict.Add(5, "Illness");
            ArtStopReasonDict.Add(6, "Out of Stock");
            ArtStopReasonDict.Add(7, "Patient Decision");
            ArtStopReasonDict.Add(8, "Planned interruption");
            ArtStopReasonDict.Add(9, "Others");
        }
        #endregion
        private static void loadLabTruenet()
        {
            labTruenetDict.Add(1, "VT: Valid, MTB detected");
            labTruenetDict.Add(2, "VN: Valid, MTB not detected");
            labTruenetDict.Add(3, "TI: MTB detected, RR indeterminate");
            labTruenetDict.Add(4, "RR: MTB detected, RR detected");
            labTruenetDict.Add(5, "I: Invalid/ No result");
            labTruenetDict.Add(6, "E: Error");
        }

        private static void loadLabResultDefault()
        {
            labResultDefault.Add(1, "Positive");
            labResultDefault.Add(2, "Negative");
            labResultDefault.Add(3, "Invalid");
        }



        #region Reverse Dictionary
        private static void loadRevEntryPoint()
        {
            RevEntryPointsDict.Add("VCT", 1);
            RevEntryPointsDict.Add("PMTCT", 2);
            RevEntryPointsDict.Add("STI", 3);
            RevEntryPointsDict.Add("TB", 4);
            RevEntryPointsDict.Add("Outpatient", 5);
            RevEntryPointsDict.Add("Inpatient", 6);
            RevEntryPointsDict.Add("Private", 7);
            RevEntryPointsDict.Add("NGO", 8);
            RevEntryPointsDict.Add("Self referred", 9);
            RevEntryPointsDict.Add("Drug treatment unit", 10);
            RevEntryPointsDict.Add("Others", 11);
            RevEntryPointsDict.Add("Transfer in Pre ART from another clinic", 12);
            RevEntryPointsDict.Add("Transfer in ART from another clinic", 13);
        }
        private static void loadRevEnrollment()
        {
            RevEnrollmentDict.Add("HIV exposed Infant", 1);
            RevEnrollmentDict.Add("TB Treatment", 2);
            RevEnrollmentDict.Add("Pregnancy", 3);
            RevEnrollmentDict.Add("Postpartum", 4);
            RevEnrollmentDict.Add("Other", 5);
        }
        private static void loadRevRiskFactor()
        {
            RevRiskFactorDict.Add("Men who have sex with men (MSM)", 1);
            RevRiskFactorDict.Add("Transgender women (TGW)", 1 << 1);
            RevRiskFactorDict.Add("Sex Worker (SW)", 1 << 2);
            RevRiskFactorDict.Add("People who inject drugs (PWID)", 1 << 3);
            RevRiskFactorDict.Add("Others", 1 << 4); 
            RevRiskFactorDict.Add("Partner of PLHIV", 1 << 5);
        }
        private static void loadRevAlcoholism()
        {
            RevAlcoholism.Add("Habitual", 1);
            RevAlcoholism.Add("Social", 2);
            RevAlcoholism.Add("Never", 3);
        }
        private static void loadRevSubType()
        {
            RevSubType.Add("Methadone", 1);
            RevSubType.Add("Buprenorphine", 2);
            RevSubType.Add("Other", 3);
        }
        private static void loadRevMaritalStatus()
        {
            RevMaritalDict.Add("Single", 1);
            RevMaritalDict.Add("Married", 2);
            RevMaritalDict.Add("Widowed", 3);
            RevMaritalDict.Add("Divorce/Separate", 4);
            RevMaritalDict.Add("Not applicable", 5);
        }
        private static void loadRevRelationship()
        {
            RevRelationshipDict.Add("Spouse, first marriage", 1);
            RevRelationshipDict.Add("Spouse, second marriage", 2);
            RevRelationshipDict.Add("Spouse, third marriage", 3);
            RevRelationshipDict.Add("Child", 4);
        }
        private static void loadRevAdherenceDict()
        {
            RevAdherenceDict.Add(">95%", 1);
            RevAdherenceDict.Add("80-95%", 2);
            RevAdherenceDict.Add("<80%", 3);
        }
        private static void loadRevWhoDict()
        {
            RevWhoDict.Add("WHO stage 1", 1);
            RevWhoDict.Add("WHO stage 2", 2);
            RevWhoDict.Add("WHO stage 3", 3);
            RevWhoDict.Add("WHO stage 4", 4);
        }
        private static void loadRevFamilyPlanning()
        {
            RevFamilyPlanningDict.Add("condoms", 1);
            RevFamilyPlanningDict.Add("oral contracept pills", 2);
            RevFamilyPlanningDict.Add("injectable/implantable hormones", 3);
            RevFamilyPlanningDict.Add("diaphram/cervical cap", 4);
            RevFamilyPlanningDict.Add("intrauterine device", 5);
            RevFamilyPlanningDict.Add("vasectomy/tubal ligation/hysterectomy", 6);
        }
        // also used in psi import
        private static void loadRevOiDict()
        {
            RevOiDcit.Add("Tubercluosis", "PTB");
            RevOiDcit.Add("Pulmonary Tuberculosis", "PTB");
            RevOiDcit.Add("Extrapulmonary Tuberculosis", "ETB");
            RevOiDcit.Add("Multidrugs resistant TB", "MDRTB");
            RevOiDcit.Add("Candidiasis", "OC");
            RevOiDcit.Add("Orophyrangeal Candidiasis", "OC");
            RevOiDcit.Add("Diarrhoea", "D");
            RevOiDcit.Add("Cryptococcal meningitis", "M");
            RevOiDcit.Add("Pneumocystis jerovici pneumonia", "PCP");
            RevOiDcit.Add("Cytomegalovirus", "CMV");
            RevOiDcit.Add("Penicilliosis", "P");
            RevOiDcit.Add("Herpes Zoster", "Z");
            RevOiDcit.Add("Genital herpes", "H");
            RevOiDcit.Add("Histoplasmosis", "HIS");
            RevOiDcit.Add("Progressive Generalized Lymphadenopathy", "PGL");
            RevOiDcit.Add("Toxoplasmosis", "T");
            RevOiDcit.Add("Recurrent vaginal candidiasis", "OC");
            RevOiDcit.Add("Oesophageal Candidiasis", "OesC");
            RevOiDcit.Add("Pruritic papular eruptions", "PPE");
            RevOiDcit.Add("Scabies", "S");
            RevOiDcit.Add("Pruritic papular eruptions", "PPE");
            RevOiDcit.Add("Seborrhoeic Pruritic", "SD");
            RevOiDcit.Add("Wasting syndrome", "W");
            RevOiDcit.Add("Other", "Other");
        }
        private static void loadRevTbTypes()
        {
            RevTbAssessmentDict.Add("No TB", 1);
            RevTbAssessmentDict.Add("TB", 2);
            RevTbAssessmentDict.Add("Not Done", 3);
        }
        private static void loadRevTbClassification()
        {
            RevTbClassificationDict.Add("Pulmonary TB", 1);
            RevTbClassificationDict.Add("Extra-Pulmonary TB", 2);
            RevTbClassificationDict.Add("Both", 3);
        }
        private static void loadRevTbDiagnosis()
        {
            RevTbDiagnosisDict.Add("Bacteriologically", 1);
            RevTbDiagnosisDict.Add("Clinically", 2);
        }
        private static void loadRevTbDrugSensitivity()
        {
            RevTbDrugSensitivityDict.Add("Sensitive", 1);
            RevTbDrugSensitivityDict.Add("Drug Resistant", 2);
        }
        private static void loadRevTbRegimen()
        {
            RevTbRegimenDict.Add("Initial Regimen", 1);
            RevTbRegimenDict.Add("Retreatment", 2);
            RevTbRegimenDict.Add("Child hood", 3);
            RevTbRegimenDict.Add("Second Line Drug", 4);
        }
        private static void loadRevTbOutcomes()
        {
            RevTbOutcomeDict.Add("Cure", 1);
            RevTbOutcomeDict.Add("Treatment completed", 2);
            RevTbOutcomeDict.Add("Treatment failure", 3);
            RevTbOutcomeDict.Add("Died", 4);
            RevTbOutcomeDict.Add("Loss to follow up", 5);
            RevTbOutcomeDict.Add("Not evaluated", 6);
            RevTbOutcomeDict.Add("Move to Second line drug", 7);
            // new
            RevTbOutcomeDict.Add("Still On Treatment", 8);
        }
        private static void loadRevIptNo()
        {
            RevIptNoDict.Add("Patient Decision", 1);
            RevIptNoDict.Add("Provider Decision", 2);
            RevIptNoDict.Add("Other", 3);
            // for psi
            RevIptNoDict.Add("Active hepatits(acute &chronic)", 3);
            RevIptNoDict.Add("Completed IPT treatment", 3);
            RevIptNoDict.Add("Suspected TB cases still in clinical evaluation", 3);
            RevIptNoDict.Add("IPT allergy", 3);
            RevIptNoDict.Add("Regular and Heavy alcoholism", 3);
            RevIptNoDict.Add("Peripheral neuropathy", 3);
            RevIptNoDict.Add("Active TB", 3);
            RevIptNoDict.Add("Currently Receiving IPT", 3);
            RevIptNoDict.Add("Patient needs additional counselling", 2);
            RevIptNoDict.Add("Out of Stock", 3);
            RevIptNoDict.Add("Other Reason", 3);
            RevIptNoDict.Add("Patient refusal", 1);
        }
        private static void loadRevIptOutcome()
        {
            RevIptOutcomeDict.Add("", 0);
            RevIptOutcomeDict.Add("Ongoing", 1);
            RevIptOutcomeDict.Add("Complete", 2);
            RevIptOutcomeDict.Add("Incomplete", 3);
            RevIptOutcomeDict.Add("Stopped", 4);
            // new
            RevIptOutcomeDict.Add("TB disease", 5);
            RevIptOutcomeDict.Add("Transfer Out", 6);
            // for psi
            RevIptOutcomeDict.Add("Complete TX >= 6 Months", 2);
            RevIptOutcomeDict.Add("Incomplete TX", 3);
            RevIptOutcomeDict.Add("Transfer out during TPT", 6);
            RevIptOutcomeDict.Add("Others", 6);
        }  
        private static void loadRev3HpOutcome()
        {
            Rev3HpOutcomeDict.Add("", 0);
            Rev3HpOutcomeDict.Add("Completed", 1);
            Rev3HpOutcomeDict.Add("Stopped", 2);
            Rev3HpOutcomeDict.Add("Loss to follow up ", 3);
            Rev3HpOutcomeDict.Add("Died", 4);
            Rev3HpOutcomeDict.Add("Developed TB ", 5);
            Rev3HpOutcomeDict.Add("Not evaluated ", 6);
        }
        private static void loadRevPrevArtType()
        {
            RevPrevArtTypeDict.Add("PMTCT", 1);
            RevPrevArtTypeDict.Add("Earlier life-long ART", 2);
            RevPrevArtTypeDict.Add("PEP", 3);
        }
        private static void loadRevPrevArtPlace()
        {
            RevPrevArtPlaceDict.Add("Public", 1);
            RevPrevArtPlaceDict.Add("Private", 2);
            RevPrevArtPlaceDict.Add("INGO", 3);
            RevPrevArtPlaceDict.Add("Other", 4);
        }
        private static void loadRevOutcomeType()
        {
            RevOutcomeTypeDict.Add("Died", 1);
            RevOutcomeTypeDict.Add("Loss to follow-up", 2);
            RevOutcomeTypeDict.Add("Transferred out", 3); 
            RevOutcomeTypeDict.Add("Ongoing", 4);
            RevOutcomeTypeDict.Add("Missing", 5);
        }
        private static void loadRevArtLine()
        {
            RevArtLineDict.Add("First line Anti-retoviral drugs", 1);
            RevArtLineDict.Add("Second line ART", 2);
            RevArtLineDict.Add("Third Line Drug", 3);
        }
        private static void loadRevArtLineConcept()
        {
            RevArtLineConceptDict.Add(OpenMRSConcepts.Obs_ART_First_Line, 1);
            RevArtLineConceptDict.Add(OpenMRSConcepts.Obs_ART_Second_Line, 2);
            RevArtLineConceptDict.Add(OpenMRSConcepts.Obs_ART_Third_Line, 3);
        }
        private static void loadRevArtType()
        {
            RevArtTypeDict.Add("PreART", 1);
            RevArtTypeDict.Add("Continue", 2);
            RevArtTypeDict.Add("Substitute", 3);
            RevArtTypeDict.Add("Switch", 4);
            RevArtTypeDict.Add("Stop", 5);
            RevArtTypeDict.Add("Restart", 6);
            RevArtTypeDict.Add("Restart_Substitute", 7);
            RevArtTypeDict.Add("Restart_Switch", 8);
        }
        private static void loadRevArtSubReason()
        {
            RevArtSubReasonDict.Add("Toxicity", 1);
            RevArtSubReasonDict.Add("Pregnancy", 2);
            RevArtSubReasonDict.Add("New TB", 3);
            RevArtSubReasonDict.Add("New Drug", 4);
            RevArtSubReasonDict.Add("Out of Stock", 5);
            RevArtSubReasonDict.Add("Others", 6);
        }
        private static void loadRevArtSwitchReason()
        {
            RevArtSwitchReasonDict.Add("Toxicity", 1);
            RevArtSwitchReasonDict.Add("Pregnancy", 2);
            RevArtSwitchReasonDict.Add("New TB", 3);
            RevArtSwitchReasonDict.Add("New Drug", 4);
            RevArtSwitchReasonDict.Add("Out of Stock", 5);
            RevArtSwitchReasonDict.Add("Failure to treatment",6);
            RevArtSwitchReasonDict.Add("Clinical", 7);
            RevArtSwitchReasonDict.Add("Immunology", 8);
            RevArtSwitchReasonDict.Add("Virology", 9);
        }
        private static void loadRevArtStopReason()
        {
            RevArtStopReasonDict.Add("Toxicity", 1);
            RevArtStopReasonDict.Add("Pregnancy", 2);
            RevArtStopReasonDict.Add("Failure", 3);
            RevArtStopReasonDict.Add("Poor Adherence", 4);
            RevArtStopReasonDict.Add("Illness", 5);
            RevArtStopReasonDict.Add("Out of Stock", 6);
            RevArtStopReasonDict.Add("Patient Decision", 7);
            RevArtStopReasonDict.Add("Planned interruption", 8);
            RevArtStopReasonDict.Add("Others", 9);
        }
        #endregion

        #region Concept Dictionary
        private static void loadEnrollmentConcept()
        {
            EnrollmentConceptDict.Add(1, 162848);
            EnrollmentConceptDict.Add(2, 162845);
            EnrollmentConceptDict.Add(3, 162846);
            EnrollmentConceptDict.Add(4, 1180);
            EnrollmentConceptDict.Add(5, 5622);
        }
        private static void loadEntryPointConcept()
        {
            EntryPointConceptDict.Add(1, 160539);
            EntryPointConceptDict.Add(2, 160538);
            EntryPointConceptDict.Add(3, 160546);
            EntryPointConceptDict.Add(4, 160541);
            EntryPointConceptDict.Add(5, 160542);
            EntryPointConceptDict.Add(6, 162869);
            EntryPointConceptDict.Add(7, 163057);
            EntryPointConceptDict.Add(8, 162867);
            EntryPointConceptDict.Add(9, 160551);
            EntryPointConceptDict.Add(10, 162868);
            EntryPointConceptDict.Add(11, 5622);    // Other
            EntryPointConceptDict.Add(12, 162870);
            EntryPointConceptDict.Add(13, 162871);
        }
        private static void loadRiskFactorConcept()
        {
            // Need to update
            RiskFactorConceptDict.Add(1, 160578);
            RiskFactorConceptDict.Add(1 << 1, 163720);
            RiskFactorConceptDict.Add(1 << 2, 160579);
            RiskFactorConceptDict.Add(1 << 3, 162915);
            RiskFactorConceptDict.Add(1 << 4, 163721);
            RiskFactorConceptDict.Add(1 << 5, 163721);
        }
        private static void loadAlcoholismConcept()
        {
            AlcoholismConceptDict.Add(1, 162921);   // habitual
            AlcoholismConceptDict.Add(2, 162922);   // social
            AlcoholismConceptDict.Add(3, 1090);     // never
        }

        private static void loadAnti_HCV_ResultConcept()
        {
            Anti_HCV_ResultConceptDict.Add(1, 664);     // Detected
            Anti_HCV_ResultConceptDict.Add(2, 163757);  // Not Dected
            Anti_HCV_ResultConceptDict.Add(3, 1067);    // Unknown
        }
        private static void loadHCV_RNA_ResultConcept()
        {
            HCV_RNA_ResultConceptDict.Add(1, 163756); // Detected
            HCV_RNA_ResultConceptDict.Add(2, 703); // Negative
            HCV_RNA_ResultConceptDict.Add(3, 1067); // Unknown
        }
        private static void loadCirrStatusConcept()
        {
            CirrStatusConceptDict.Add(1, 163766); // No Cirrhosis
            CirrStatusConceptDict.Add(2, 163767); // Compensated Cirrhosis
            CirrStatusConceptDict.Add(3, 163768); //  Decompensated Cirrhosis
            CirrStatusConceptDict.Add(4, 1067); // Unknown
        }
        private static void loadHepaStatusConcept()
        {
            HepaStatusConceptDict.Add(1, 1065); // Yes
            HepaStatusConceptDict.Add(2, 1066); // No
            HepaStatusConceptDict.Add(3, 152453); //  Family History
            HepaStatusConceptDict.Add(4, 1067); // Unknown
        }

        private static void loadTreatEligConcept()
        {
            TreatEligConceptDict.Add(1, 163771); // Eligible for treatment
            TreatEligConceptDict.Add(2, 163772); // Not eligible for treatment
            TreatEligConceptDict.Add(3, 163773); //  On waiting list
            TreatEligConceptDict.Add(4, 163774); // Refer to specialist
        }       
        private static void loadPreTreatmentStatusConcept()
        {
            PreTreatmentStatusConceptDict.Add(1, 163776); // Naive
            PreTreatmentStatusConceptDict.Add(2, 163777); // Experienced(DAA based)
            PreTreatmentStatusConceptDict.Add(3, 163778); // Experienced(Peg.INF based)
            PreTreatmentStatusConceptDict.Add(4, 1067);   // Unknown
        }
        private static void loadPreTreatoutcomeConcept()
        {
            PreTreatoutcomeConceptDict.Add(1, 163689); // 	SVR Achieved
            PreTreatoutcomeConceptDict.Add(2, 163690); // 	Did Not Achieve SVR
            PreTreatoutcomeConceptDict.Add(3, 163781); // 	Treatment Defaulter
            PreTreatoutcomeConceptDict.Add(4, 159836); // 	Treatment Discontinued
            PreTreatoutcomeConceptDict.Add(5, 163782); // 	Treatment Completed and SVR Not Done
            PreTreatoutcomeConceptDict.Add(6, 163783); // 	Death Attributable to HCV
            PreTreatoutcomeConceptDict.Add(7, 163784); // 	Death Attributable to other causes
        }

        private static void loadTreatoutcomeConcept()
        {
            TreatOutcomeConceptDict.Add(1, 163689); // 	SVR Achieved
            TreatOutcomeConceptDict.Add(2, 163690); // 	Did Not Achieve SVR
            TreatOutcomeConceptDict.Add(3, 163781); // 	Treatment Defaulter
            TreatOutcomeConceptDict.Add(4, 159836); // 	Treatment Discontinued
            TreatOutcomeConceptDict.Add(5, 163782); // 	Treatment Completed and SVR Not Done
            TreatOutcomeConceptDict.Add(6, 163783); // 	Death Attributable to HCV
            TreatOutcomeConceptDict.Add(7, 163784); // 	Death Attributable to other causes
        }

        private static void loadHCV_VL_TestConcept()
        {
            HCV_VL_TestConceptDict.Add(1, 163756); // Detected
            HCV_VL_TestConceptDict.Add(2, 703); // Negative
            HCV_VL_TestConceptDict.Add(3, 1067); // Unknown
        }
        private static void loadPrevArtTypeConcept()
        {
            PrevARTTypeConceptDict.Add(1, 160538);
            PrevARTTypeConceptDict.Add(2, 163047);
            PrevARTTypeConceptDict.Add(3, 1691);    // POST
            PrevARTTypeConceptDict.Add(4, 163048);    // PREP
        }
        private static void loadPrevArtPlaceConcept()
        {
            PrevARTPlaceConceptDict.Add(1, 163056); // public
            PrevARTPlaceConceptDict.Add(2, 163057); // private
            PrevARTPlaceConceptDict.Add(3, 163098); // INGO
            PrevARTPlaceConceptDict.Add(4, 5622);   // other
        }
        private static void loadRevPrevArtPlaceConcept()
        {
            RevPrevARTPlaceConceptDict.Add(163056, 1); // public
            RevPrevARTPlaceConceptDict.Add(163057, 2); // private
            RevPrevARTPlaceConceptDict.Add(163098, 3); // INGO
            RevPrevARTPlaceConceptDict.Add(5622, 4);   // other
        }
        private static void loadMaritalConcept()
        {
            MaritalConceptDict.Add(1, 135704);
            MaritalConceptDict.Add(2, 5555);
            MaritalConceptDict.Add(3, 1059);
            MaritalConceptDict.Add(4, 1058);
            MaritalConceptDict.Add(5, 1175);
        }
        private static void loadRelationShipConcept()
        {
            RelationshipConceptDict.Add(1, 163121);
            RelationshipConceptDict.Add(2, 163122);
            RelationshipConceptDict.Add(3, 163123);
            RelationshipConceptDict.Add(4, 163124);
        }
        private static void loadFamilyHivStatusConcept()
        {
            FamilyHivStatusConceptDict.Add(1, 703);     //+
            FamilyHivStatusConceptDict.Add(2, 664);     //-
            FamilyHivStatusConceptDict.Add(3, 1067);     //unknown
        }
        private static void loadTbClassificationConcept()
        {
            TbClassificationConceptDict.Add(1, 42);
            TbClassificationConceptDict.Add(2, 156204);
            TbClassificationConceptDict.Add(3, 163055);
        }
        private static void loadTbDiagnosisConcept()
        {
            TbDiagnosisConcept.Add(1, 162873);
            TbDiagnosisConcept.Add(2, 162874);
        }
        private static void loadTbRegimenConcept()
        {
            TbRegimenConceptDict.Add(1, 162880);
            TbRegimenConceptDict.Add(2, 162881);
            TbRegimenConceptDict.Add(3, 162882);
            TbRegimenConceptDict.Add(4, 162883);
        }
        private static void loadTbDrugSensitivityConcept()
        {
            TbDrugSensitivityConceptDict.Add(1, 162877);
            TbDrugSensitivityConceptDict.Add(2, 162878);
        }
        private static void loadTbOutcomeConcept()
        {
            TbOutcomeConceptDict.Add(1, 159791);
            TbOutcomeConceptDict.Add(2, 160035);
            TbOutcomeConceptDict.Add(3, 159874);
            TbOutcomeConceptDict.Add(4, 160034);
            TbOutcomeConceptDict.Add(5, 160031);
            TbOutcomeConceptDict.Add(6, 162903);
            TbOutcomeConceptDict.Add(7, 162904);
            TbOutcomeConceptDict.Add(8, 163522);        // ongoing
        }
        private static void loadIptNoConcept()
        {
            IptNoConceptDict.Add(1, 163619);
            IptNoConceptDict.Add(2, 163618);
            IptNoConceptDict.Add(3, 163620);
        }
        private static void loadIptYesConcept()
        {
            IptYesConceptDict.Add(1, 163623);   // ongoing
            IptYesConceptDict.Add(2, 1267);     // compelete
            IptYesConceptDict.Add(3, 163624);   // incomplete
            IptYesConceptDict.Add(4, 163625);   // stopped
            IptYesConceptDict.Add(5, 163625);   // TB disease
            IptYesConceptDict.Add(6, 163733);   //Transfer Out
        }       
        private static void load3HPYesConcept()
        {
            Three3HPYesConceptDict.Add(1, 1267);     // compelete
            Three3HPYesConceptDict.Add(2, 163670);   // stopped
            Three3HPYesConceptDict.Add(3, 160031);   // Loss to follow up
            Three3HPYesConceptDict.Add(4, 160034);   // dies
            Three3HPYesConceptDict.Add(5, 163747);   // Developed TB
            Three3HPYesConceptDict.Add(6, 162903);   //Not evaliuated
        }
        private static void loadWhoStagingConcept()
        {
            WhoStagingConceptDict.Add(1, 1204);
            WhoStagingConceptDict.Add(2, 1205);
            WhoStagingConceptDict.Add(3, 1206);
            WhoStagingConceptDict.Add(4, 1207);
        }
        private static void loadPerformanceConcept()
        {
            PerformanceConceptDict.Add(1, 162887);
            PerformanceConceptDict.Add(2, 162888);
            PerformanceConceptDict.Add(3, 162889);
        }
        private static void loadArtSideEffectsConcept()
        {
            ArtSideEffectsConceptDict.Add("Sk", 512);
            ArtSideEffectsConceptDict.Add("Na", 5978);
            ArtSideEffectsConceptDict.Add("Vo", 163077);
            ArtSideEffectsConceptDict.Add("Di", 126626);
            ArtSideEffectsConceptDict.Add("Ne", 133069);
            ArtSideEffectsConceptDict.Add("Ja", 159098);
            ArtSideEffectsConceptDict.Add("An", 121629);
            ArtSideEffectsConceptDict.Add("Fa", 140501);
            ArtSideEffectsConceptDict.Add("Ha", 139084);
            ArtSideEffectsConceptDict.Add("Fe", 140238);
            ArtSideEffectsConceptDict.Add("Hs", 137781);
            ArtSideEffectsConceptDict.Add("De", 163027);
            ArtSideEffectsConceptDict.Add("Pa", 149607);
            ArtSideEffectsConceptDict.Add("Li", 135761);
            ArtSideEffectsConceptDict.Add("Ds", 163078);
        }
        private static void loadArtSubConcept()
        {
            ArtSubConceptDict.Add(1, 102);
            ArtSubConceptDict.Add(2, 1434);
            ArtSubConceptDict.Add(3, 160567);
            ArtSubConceptDict.Add(4, 160561);
            ArtSubConceptDict.Add(5, 1754);
            ArtSubConceptDict.Add(6, 5622);
        }
        private static void loadArtSwitchConcept()
        {
            ArtSwitchConceptDict.Add(1, 102);
            ArtSwitchConceptDict.Add(2, 1434);
            ArtSwitchConceptDict.Add(3, 160567);
            ArtSwitchConceptDict.Add(4, 160561);
            ArtSwitchConceptDict.Add(5, 1754);
            ArtSwitchConceptDict.Add(6, 843);
            ArtSwitchConceptDict.Add(7, 162874);
            ArtSwitchConceptDict.Add(8, 160566);
            ArtSwitchConceptDict.Add(9, 160569);
        }
        private static void loadArtStopConcept()
        {
            ArtStopConceptDict.Add(1, 102);
            ArtStopConceptDict.Add(2, 162846);
            ArtStopConceptDict.Add(3, 159874);
            ArtStopConceptDict.Add(4, 159598);
            ArtStopConceptDict.Add(5, 137793);
            ArtStopConceptDict.Add(6, 1754);
            ArtStopConceptDict.Add(7, 162905);
            ArtStopConceptDict.Add(8, 160016);
            ArtStopConceptDict.Add(9, 5622);
        }
        private static void loadFPConcept()
        {
            FPConceptDict.Add(1, 190);
            FPConceptDict.Add(2, 163031);
            FPConceptDict.Add(3, 163033);
            FPConceptDict.Add(4, 5275);
            FPConceptDict.Add(5, 159589);
            FPConceptDict.Add(6, 5622);
        }
        private static void loadLabHistoryConcept()
        {
            LabHistoryConceptDict.Add("HIV DNA", 1030);
            LabHistoryConceptDict.Add("HIV RNA", 83422);
            LabHistoryConceptDict.Add("Viral Load", 856);
            LabHistoryConceptDict.Add("CD4", 5497);
        }
        #endregion

        #region Townships
        private static void loadTownshipConcept()
        {
            TownshipsConceptDict.Add("Ahlone", 163164);
            TownshipsConceptDict.Add("Aik Chan (Ai' Chun)", 163291);
            TownshipsConceptDict.Add("Amarapura", 163372);
            TownshipsConceptDict.Add("Ann", 163479);
            TownshipsConceptDict.Add("Aunglan", 163340);
            TownshipsConceptDict.Add("Aungmyaythazan", 163361);
            TownshipsConceptDict.Add("Ayadaw", 163450);
            TownshipsConceptDict.Add("Bago", 163161);
            TownshipsConceptDict.Add("Bahan", 163150);
            TownshipsConceptDict.Add("Banmauk", 163428);
            TownshipsConceptDict.Add("Bawlake", 163288);
            TownshipsConceptDict.Add("Bhamo", 163258);
            TownshipsConceptDict.Add("Bilin", 163436);
            TownshipsConceptDict.Add("Bogale", 163155);
            TownshipsConceptDict.Add("Bokpyin", 163232);
            TownshipsConceptDict.Add("Botahtaung", 163204);
            TownshipsConceptDict.Add("Budalin", 163453);
            TownshipsConceptDict.Add("Buthidaung", 163473);
            TownshipsConceptDict.Add("Chanayethazan", 163364);
            TownshipsConceptDict.Add("Chanmyathazi", 163368);
            TownshipsConceptDict.Add("Chauk", 163312);
            TownshipsConceptDict.Add("Chaung-U", 163449);
            TownshipsConceptDict.Add("Chaungzon", 163425);
            TownshipsConceptDict.Add("Chinshwehaw Sub-township (Kokang SAZ)", 163313);
            TownshipsConceptDict.Add("Chipwi", 163248);
            TownshipsConceptDict.Add("Cocokyun", 163175);
            TownshipsConceptDict.Add("Dagon", 163151);
            TownshipsConceptDict.Add("Dagon Myothit (East)", 163198);
            TownshipsConceptDict.Add("Dagon Myothit (North)", 163200);
            TownshipsConceptDict.Add("Dagon Myothit (Seikkan)", 163195);
            TownshipsConceptDict.Add("Dagon Myothit (South)", 163202);
            TownshipsConceptDict.Add("Daik-U", 163172);
            TownshipsConceptDict.Add("Dala", 163178);
            TownshipsConceptDict.Add("Danubyu", 163152);
            TownshipsConceptDict.Add("Dawbon", 163208);
            TownshipsConceptDict.Add("Dawei", 163249);
            TownshipsConceptDict.Add("Dedaye", 163159);
            TownshipsConceptDict.Add("Demoso", 163281);
            TownshipsConceptDict.Add("Det Khi Na Thi Ri", 163443);
            TownshipsConceptDict.Add("Einme", 163142);
            TownshipsConceptDict.Add("Falam", 163221);
            TownshipsConceptDict.Add("Gangaw", 163354);
            TownshipsConceptDict.Add("Gwa", 163476);
            TownshipsConceptDict.Add("Gyobingauk", 163219);
            TownshipsConceptDict.Add("Hakha", 163223);
            TownshipsConceptDict.Add("Hinthada", 163135);
            TownshipsConceptDict.Add("Hkamti", 163406);
            TownshipsConceptDict.Add("Hkun Mar (Hkwin Ma)", 163299);
            TownshipsConceptDict.Add("Hlaing", 163158);
            TownshipsConceptDict.Add("Hlaingbwe", 163298);
            TownshipsConceptDict.Add("Hlaingtharya", 163218);
            TownshipsConceptDict.Add("Hlegu", 163224);
            TownshipsConceptDict.Add("Hmawbi", 163227);
            TownshipsConceptDict.Add("Ho Tawng (Ho Tao)", 163257);
            TownshipsConceptDict.Add("Homalin", 163404);
            TownshipsConceptDict.Add("Hopang", 163323);
            TownshipsConceptDict.Add("Hopong", 163394);
            TownshipsConceptDict.Add("Hpa-An", 163294);
            TownshipsConceptDict.Add("Hpakant", 163256);
            TownshipsConceptDict.Add("Hpapun", 163300);
            TownshipsConceptDict.Add("Hpasawng", 163290);
            TownshipsConceptDict.Add("Hpruso", 163283);
            TownshipsConceptDict.Add("Hsawng Hpa (Saun Pha)", 163301);
            TownshipsConceptDict.Add("Hseni", 163359);
            TownshipsConceptDict.Add("Hsihseng", 163393);
            TownshipsConceptDict.Add("Hsipaw", 163335);
            TownshipsConceptDict.Add("Htantabin", 163187);
            TownshipsConceptDict.Add("Indaw", 163435);
            TownshipsConceptDict.Add("Ingapu", 163140);
            TownshipsConceptDict.Add("Injangyang", 163244);
            TownshipsConceptDict.Add("Insein", 163230);
            TownshipsConceptDict.Add("Ka Lawng Hpar", 163293);
            TownshipsConceptDict.Add("Kalaw", 163392);
            TownshipsConceptDict.Add("Kale", 163419);
            TownshipsConceptDict.Add("Kalewa", 163416);
            TownshipsConceptDict.Add("Kamaryut", 163156);
            TownshipsConceptDict.Add("Kamma", 163338);
            TownshipsConceptDict.Add("Kanbalu", 163463);
            TownshipsConceptDict.Add("Kangyidaunt", 163129);
            TownshipsConceptDict.Add("Kani", 163444);
            TownshipsConceptDict.Add("Kanpetlet", 163236);
            TownshipsConceptDict.Add("Katha", 163438);
            TownshipsConceptDict.Add("Kawa", 163165);
            TownshipsConceptDict.Add("Kawhmu", 163182);
            TownshipsConceptDict.Add("Kawkareik", 163306);
            TownshipsConceptDict.Add("Kawlin", 163426);
            TownshipsConceptDict.Add("Kawng Min Hsang", 163302);
            TownshipsConceptDict.Add("Kawthoung", 163234);
            TownshipsConceptDict.Add("Kayan", 163186);
            TownshipsConceptDict.Add("Kengtung", 163277);
            TownshipsConceptDict.Add("Khaunglanhpu", 163275);
            TownshipsConceptDict.Add("Khin-U", 163466);
            TownshipsConceptDict.Add("Konkyan", 163320);
            TownshipsConceptDict.Add("Konkyan (Kokang SAZ)", 163317);
            TownshipsConceptDict.Add("Kungyangon", 163180);
            TownshipsConceptDict.Add("Kunhing", 163376);
            TownshipsConceptDict.Add("Kunlong", 163324);
            TownshipsConceptDict.Add("Kutkai", 163341);
            TownshipsConceptDict.Add("Kyaiklat", 163157);
            TownshipsConceptDict.Add("Kyaikmaraw", 163424);
            TownshipsConceptDict.Add("Kyaikto", 163434);
            TownshipsConceptDict.Add("Kyainseikgyi", 163308);
            TownshipsConceptDict.Add("Kyangin", 163139);
            TownshipsConceptDict.Add("Kyaukkyi", 163181);
            TownshipsConceptDict.Add("Kyaukme", 163339);
            TownshipsConceptDict.Add("Kyaukpadaung", 163405);
            TownshipsConceptDict.Add("Kyaukpyu", 163475);
            TownshipsConceptDict.Add("Kyaukse", 163387);
            TownshipsConceptDict.Add("Kyauktada", 163173);
            TownshipsConceptDict.Add("Kyauktaga", 163170);
            TownshipsConceptDict.Add("Kyauktan", 163190);
            TownshipsConceptDict.Add("Kyauktaw", 163458);
            TownshipsConceptDict.Add("Kyaunggon", 163134);
            TownshipsConceptDict.Add("Kyeemyindaing", 163162);
            TownshipsConceptDict.Add("Kyethi", 163374);
            TownshipsConceptDict.Add("Kyonpyaw", 163132);
            TownshipsConceptDict.Add("Kyunhla", 163462);
            TownshipsConceptDict.Add("Kyunsu", 163239);
            TownshipsConceptDict.Add("Labutta", 163143);
            TownshipsConceptDict.Add("Lahe", 163401);
            TownshipsConceptDict.Add("Laihka", 163379);
            TownshipsConceptDict.Add("Langkho", 163367);
            TownshipsConceptDict.Add("Lanmadaw", 163169);
            TownshipsConceptDict.Add("Lashio", 163360);
            TownshipsConceptDict.Add("Latha", 163166);
            TownshipsConceptDict.Add("Laukkaing", 163322);
            TownshipsConceptDict.Add("Laukkaing (Kokang SAZ)", 163314);
            TownshipsConceptDict.Add("Launglon", 163247);
            TownshipsConceptDict.Add("Lawksawk", 163386);
            TownshipsConceptDict.Add("Lay Shi", 163402);
            TownshipsConceptDict.Add("Lemyethna", 163137);
            TownshipsConceptDict.Add("Letpadan", 163203);
            TownshipsConceptDict.Add("Lewe", 163448);
            TownshipsConceptDict.Add("Lin Haw", 163295);
            TownshipsConceptDict.Add("Loikaw", 163279);
            TownshipsConceptDict.Add("Loilen", 163380);
            TownshipsConceptDict.Add("Long Htan", 163297);
            TownshipsConceptDict.Add("Mabein", 163328);
            TownshipsConceptDict.Add("Machanbaw", 163271);
            TownshipsConceptDict.Add("Madaya", 163377);
            TownshipsConceptDict.Add("Magway", 163309);
            TownshipsConceptDict.Add("Mahaaungmyay", 163366);
            TownshipsConceptDict.Add("Mahlaing", 163417);
            TownshipsConceptDict.Add("Man Man Hseng", 163287);
            TownshipsConceptDict.Add("Man Tun", 163305);
            TownshipsConceptDict.Add("Mansi", 163264);
            TownshipsConceptDict.Add("Manton", 163326);
            TownshipsConceptDict.Add("Matman", 163318);
            TownshipsConceptDict.Add("Matupi", 163233);
            TownshipsConceptDict.Add("Maubin", 163146);
            TownshipsConceptDict.Add("Maungdaw", 163471);
            TownshipsConceptDict.Add("Mawkmai", 163363);
            TownshipsConceptDict.Add("Mawlaik", 163411);
            TownshipsConceptDict.Add("Mawlamyine", 163422);
            TownshipsConceptDict.Add("Mawlamyinegyun", 163145);
            TownshipsConceptDict.Add("Mayangone", 163154);
            TownshipsConceptDict.Add("Meiktila", 163414);
            TownshipsConceptDict.Add("Mese", 163292);
            TownshipsConceptDict.Add("Minbu", 163321);
            TownshipsConceptDict.Add("Minbya", 163460);
            TownshipsConceptDict.Add("Mindat", 163231);
            TownshipsConceptDict.Add("Mindon", 163336);
            TownshipsConceptDict.Add("Mingaladon", 163229);
            TownshipsConceptDict.Add("Mingalartaungnyunt", 163193);
            TownshipsConceptDict.Add("Mingin", 163415);
            TownshipsConceptDict.Add("Minhla", 163207);
            TownshipsConceptDict.Add("Mogaung", 163255);
            TownshipsConceptDict.Add("Mogoke", 163383);
            TownshipsConceptDict.Add("Mohnyin", 163253);
            TownshipsConceptDict.Add("Momauk", 163262);
            TownshipsConceptDict.Add("Mong Hpen", 163259);
            TownshipsConceptDict.Add("Mong Kar", 163252);
            TownshipsConceptDict.Add("Mong Pawk", 163254);
            TownshipsConceptDict.Add("Monghpyak", 163263);
            TownshipsConceptDict.Add("Monghsat", 163270);
            TownshipsConceptDict.Add("Monghsu", 163369);
            TownshipsConceptDict.Add("Mongkaing", 163371);
            TownshipsConceptDict.Add("Mongkhet", 163276);
            TownshipsConceptDict.Add("Mongla", 163272);
            TownshipsConceptDict.Add("Mongmao", 163347);
            TownshipsConceptDict.Add("Mongmit", 163331);
            TownshipsConceptDict.Add("Mongnai", 163365);
            TownshipsConceptDict.Add("Mongpan", 163362);
            TownshipsConceptDict.Add("Mongping", 163269);
            TownshipsConceptDict.Add("Mongton", 163267);
            TownshipsConceptDict.Add("Mongyai", 163357);
            TownshipsConceptDict.Add("Mongyang", 163274);
            TownshipsConceptDict.Add("Mongyawng", 163261);
            TownshipsConceptDict.Add("Monyo", 163217);
            TownshipsConceptDict.Add("Monywa", 163455);
            TownshipsConceptDict.Add("Mrauk-U", 163456);
            TownshipsConceptDict.Add("Mudon", 163429);
            TownshipsConceptDict.Add("Munaung", 163477);
            TownshipsConceptDict.Add("Muse", 163345);
            TownshipsConceptDict.Add("Myaing", 163348);
            TownshipsConceptDict.Add("Myanaung", 163138);
            TownshipsConceptDict.Add("Myaung", 163469);
            TownshipsConceptDict.Add("Myaungmya", 163141);
            TownshipsConceptDict.Add("Myawaddy", 163304);
            TownshipsConceptDict.Add("Myebon", 163465);
            TownshipsConceptDict.Add("Myeik", 163241);
            TownshipsConceptDict.Add("Myingyan", 163399);
            TownshipsConceptDict.Add("Myinmu", 163472);
            TownshipsConceptDict.Add("Myitkyina", 163240);
            TownshipsConceptDict.Add("Myittha", 163391);
            TownshipsConceptDict.Add("Myothit", 163316);
            TownshipsConceptDict.Add("Nam Hkam Wu", 163284);
            TownshipsConceptDict.Add("Nam Hpai", 163250);
            TownshipsConceptDict.Add("Nam Tit", 163310);
            TownshipsConceptDict.Add("Namhkan", 163343);
            TownshipsConceptDict.Add("Namhsan", 163333);
            TownshipsConceptDict.Add("Namtu", 163334);
            TownshipsConceptDict.Add("Nansang", 163378);
            TownshipsConceptDict.Add("Nanyun", 163398);
            TownshipsConceptDict.Add("Nar Kawng", 163282);
            TownshipsConceptDict.Add("Nar Wee (Na Wi)", 163307);
            TownshipsConceptDict.Add("Narphan", 163351);
            TownshipsConceptDict.Add("Natmauk", 163319);
            TownshipsConceptDict.Add("Natogyi", 163403);
            TownshipsConceptDict.Add("Nattalin", 163215);
            TownshipsConceptDict.Add("Nawng Hkit", 163286);
            TownshipsConceptDict.Add("Nawnghkio", 163337);
            TownshipsConceptDict.Add("Nawngmun", 163273);
            TownshipsConceptDict.Add("Ngape", 163327);
            TownshipsConceptDict.Add("Ngapudaw", 163131);
            TownshipsConceptDict.Add("Ngazun", 163407);
            TownshipsConceptDict.Add("North Okkalapa", 163211);
            TownshipsConceptDict.Add("Nyaungdon", 163149);
            TownshipsConceptDict.Add("Nyaunglebin", 163168);
            TownshipsConceptDict.Add("Nyaungshwe", 163395);
            TownshipsConceptDict.Add("Nyaung-U", 163409);
            TownshipsConceptDict.Add("Oke Ta Ra Thi Ri", 163451);
            TownshipsConceptDict.Add("Okpho", 163209);
            TownshipsConceptDict.Add("Oktwin", 163185);
            TownshipsConceptDict.Add("Pabedan", 163171);
            TownshipsConceptDict.Add("Padaung", 163194);
            TownshipsConceptDict.Add("Pakokku", 163344);
            TownshipsConceptDict.Add("Palaw", 163237);
            TownshipsConceptDict.Add("Pale", 163440);
            TownshipsConceptDict.Add("Paletwa", 163238);
            TownshipsConceptDict.Add("Pang Hkam", 163280);
            TownshipsConceptDict.Add("Pang Yang", 163278);
            TownshipsConceptDict.Add("Pangsang", 163353);
            TownshipsConceptDict.Add("Pangwaun", 163349);
            TownshipsConceptDict.Add("Pantanaw", 163147);
            TownshipsConceptDict.Add("Pathein", 163128);
            TownshipsConceptDict.Add("Patheingyi", 163373);
            TownshipsConceptDict.Add("Pauk", 163350);
            TownshipsConceptDict.Add("Paukkhaung", 163191);
            TownshipsConceptDict.Add("Pauktaw", 163468);
            TownshipsConceptDict.Add("Paung", 163433);
            TownshipsConceptDict.Add("Paungbyin", 163408);
            TownshipsConceptDict.Add("Paungde", 163196);
            TownshipsConceptDict.Add("Pazundaung", 163205);
            TownshipsConceptDict.Add("Pekon", 163382);
            TownshipsConceptDict.Add("Phyu", 163183);
            TownshipsConceptDict.Add("Pindaya", 163390);
            TownshipsConceptDict.Add("Pinlaung", 163384);
            TownshipsConceptDict.Add("Pinlebu", 163421);
            TownshipsConceptDict.Add("Poke Ba Thi Ri", 163445);
            TownshipsConceptDict.Add("Ponnagyun", 163454);
            TownshipsConceptDict.Add("Puta-O", 163266);
            TownshipsConceptDict.Add("Pwintbyu", 163325);
            TownshipsConceptDict.Add("Pyapon", 163153);
            TownshipsConceptDict.Add("Pyawbwe", 163412);
            TownshipsConceptDict.Add("Pyay", 163189);
            TownshipsConceptDict.Add("Pyigyitagon", 163370);
            TownshipsConceptDict.Add("Pyinmana", 163446);
            TownshipsConceptDict.Add("Pyinoolwin", 163375);
            TownshipsConceptDict.Add("Ramree", 163478);
            TownshipsConceptDict.Add("Rathedaung", 163470);
            TownshipsConceptDict.Add("Sagaing", 163474);
            TownshipsConceptDict.Add("Salin", 163329);
            TownshipsConceptDict.Add("Salingyi", 163442);
            TownshipsConceptDict.Add("Sanchaung", 163160);
            TownshipsConceptDict.Add("Saw", 163358);
            TownshipsConceptDict.Add("Seikgyikanaungto", 163177);
            TownshipsConceptDict.Add("Seikkan", 163148);
            TownshipsConceptDict.Add("Seikphyu", 163352);
            TownshipsConceptDict.Add("Shadaw", 163285);
            TownshipsConceptDict.Add("Shwebo", 163467);
            TownshipsConceptDict.Add("Shwedaung", 162199);
            TownshipsConceptDict.Add("Shwegu", 163260);
            TownshipsConceptDict.Add("Shwegyin", 163174);
            TownshipsConceptDict.Add("Shwepyithar", 163220);
            TownshipsConceptDict.Add("Sidoktaya", 163330);
            TownshipsConceptDict.Add("Sinbaungwe", 163342);
            TownshipsConceptDict.Add("Singu", 163381);
            TownshipsConceptDict.Add("Sintgaing", 163389);
            TownshipsConceptDict.Add("Sittwe", 163452);
            TownshipsConceptDict.Add("South Okkalapa", 163213);
            TownshipsConceptDict.Add("Sumprabum", 163268);
            TownshipsConceptDict.Add("Tabayin", 163459);
            TownshipsConceptDict.Add("Tachileik", 163265);
            TownshipsConceptDict.Add("Tada-U", 163397);
            TownshipsConceptDict.Add("Taikkyi", 163222);
            TownshipsConceptDict.Add("Tamu", 163413);
            TownshipsConceptDict.Add("Tamwe", 163206);
            TownshipsConceptDict.Add("Tanai", 163246);
            TownshipsConceptDict.Add("Tangyan", 163355);
            TownshipsConceptDict.Add("Tanintharyi", 163235);
            TownshipsConceptDict.Add("Tatkon", 163441);
            TownshipsConceptDict.Add("Taungdwingyi", 163315);
            TownshipsConceptDict.Add("Taunggyi", 163396);
            TownshipsConceptDict.Add("Taungoo", 163176);
            TownshipsConceptDict.Add("Taungtha", 163400);
            TownshipsConceptDict.Add("Taze", 163457);
            TownshipsConceptDict.Add("Tedim", 163226);
            TownshipsConceptDict.Add("Thabaung", 163130);
            TownshipsConceptDict.Add("Thabeikkyin", 163385);
            TownshipsConceptDict.Add("Thaketa", 163210);
            TownshipsConceptDict.Add("Thanatpin", 163163);
            TownshipsConceptDict.Add("Thanbyuzayat", 163427);
            TownshipsConceptDict.Add("Thandaunggyi", 163303);
            TownshipsConceptDict.Add("Thandwe", 163480);
            TownshipsConceptDict.Add("Thanlyin", 163192);
            TownshipsConceptDict.Add("Thantlang", 163225);
            TownshipsConceptDict.Add("Thaton", 163431);
            TownshipsConceptDict.Add("Thayarwady", 163201);
            TownshipsConceptDict.Add("Thayet", 163332);
            TownshipsConceptDict.Add("Thayetchaung", 163245);
            TownshipsConceptDict.Add("Thazi", 163418);
            TownshipsConceptDict.Add("Thegon", 163197);
            TownshipsConceptDict.Add("Thingangyun", 163216);
            TownshipsConceptDict.Add("Thongwa", 163188);
            TownshipsConceptDict.Add("Tigyaing", 163432);
            TownshipsConceptDict.Add("Tilin", 163356);
            TownshipsConceptDict.Add("Tonzang", 163228);
            TownshipsConceptDict.Add("Toungup", 163481);
            TownshipsConceptDict.Add("Tsawlaw", 163251);
            TownshipsConceptDict.Add("Twantay", 163184);
            TownshipsConceptDict.Add("Waingmaw", 163242);
            TownshipsConceptDict.Add("Wakema", 163144);
            TownshipsConceptDict.Add("Waw", 163167);
            TownshipsConceptDict.Add("Wetlet", 163464);
            TownshipsConceptDict.Add("Wundwin", 163420);
            TownshipsConceptDict.Add("Wuntho", 163423);
            TownshipsConceptDict.Add("Yamethin", 163410);
            TownshipsConceptDict.Add("Yankin", 163214);
            TownshipsConceptDict.Add("Yawng Lin", 163296);
            TownshipsConceptDict.Add("Ye", 163430);
            TownshipsConceptDict.Add("Yebyu", 163243);
            TownshipsConceptDict.Add("Yedashe", 163179);
            TownshipsConceptDict.Add("Yegyi", 163133);
            TownshipsConceptDict.Add("Yenangyaung", 163311);
            TownshipsConceptDict.Add("Yesagyo", 163346);
            TownshipsConceptDict.Add("Ye-U", 163461);
            TownshipsConceptDict.Add("Yin Pang", 163289);
            TownshipsConceptDict.Add("Yinmarbin", 163447);
            TownshipsConceptDict.Add("Ywangan", 163388);
            TownshipsConceptDict.Add("Za Bu Thi Ri", 163439);
            TownshipsConceptDict.Add("Zalun", 163136);
            TownshipsConceptDict.Add("Zay Yar Thi Ri", 163437);
            TownshipsConceptDict.Add("Zigon", 163212);
        }
        #endregion
    }
}
