namespace OpenMRSLite.Models.OpenMRS
{
    public class OpenMRSCodes
    {
        #region Global Property
        public static string GP_Location = "kenyaemr.defaultLocation";
        public static string GP_IdPrefix = "patient.identifierPrefix";
        #endregion

        #region Location Attribute Type
        public static int LAT_Master_Facility_Code = 1;
        public static int LAT_Official_Landline = 2;
        public static int LAT_Official_Mobile = 3;
        public static int LAT_Official_Fax = 4;
        #endregion

        #region Person Attributes Types
        public static int PAT_Race = 1;
        public static int PAT_Birthplace = 2;
        public static int PAT_Citizenship = 3;
        public static int PAT_Mother_Name = 4;
        public static int PAT_Civil_Status = 5;
        public static int PAT_Health_District = 6;
        public static int PAT_Health_Center = 7;
        public static int PAT_Telephone = 8;
        public static int PAT_Email = 9;
        public static int PAT_SubChief_Name = 10;
        public static int PAT_Supporter_Name = 11;
        public static int PAT_Supporter_Relationship = 12;
        public static int PAT_Supporter_Contact = 13;
        public static int PAT_Supporter_Address = 14;
        public static int PAT_Father_Name = 15;
        public static int PAT_Previous_Clinic_Name = 16;
        public static int PAT_HIV_Confirmation = 17;
        public static int PAT_HIV_Confirm_Place = 18;
        public static int PAT_HIV_Confirm_Date = 19;
        public static int PAT_National_ID = 20;
        public static int PAT_Place_of_Birth = 21;
        #endregion

        #region Patient Identifier Type
        public static int PIT_OpenMRS_Identifier_Number = 1;
        public static int PIT_Old_ID = 2;
        public static int PIT_OpenMRS_ID = 3;
        public static int PIT_Patient_Clinic_Number = 4;
        public static int PIT_National_ID = 5;
        public static int PIT_Unique_Patient_Number = 6;
        public static int PIT_HEI_ID_Number = 7;
        public static int PIT_TB_Reg_Number = 8;
        public static int PIT_Pre_ART_Reg_Number = 9;
        public static int PIT_NAP_ART_Reg_Number = 10;
        public static int PIT_INGO_ART_Reg_Number = 11;
        public static int PIT_Patient_ID = 12;
        public static int PIT_HCV_Number = 15;
        #endregion

        #region Program ID
        public static int PROGRAM_HIV = 1;
        public static int PROGRAM_MCH_CHILD = 2;
        public static int PROGRAM_MCH_MOTHER = 3;
        public static int PROGRAM_TB = 4;
        public static int PROGRAM_ART = 5;
        public static int PROGRAM_HCV = 6;
        #endregion

        #region Visit Type ID
        public static int VISIT_FU = 1;
        public static int VISIT_NEW = 2;
        #endregion

        #region Visit Attribute Type
        public static int VAT_Source = 1;
        public static int VAT_NEW_PT = 2;
        #endregion

        #region Form ID
        public static int FORM_Clinical_Encounter = 1;
        public static int FORM_Lab_Results = 2;
        public static int FORM_Obstetric_History = 3;
        public static int FORM_Other_Medications = 4;
        public static int FORM_Hospital_Discharge = 5;
        public static int FORM_Surgical_Medical_History = 6;
        public static int FORM_Record_Vitals = 7;
        public static int FORM_HIV_Enrollment = 8;
        public static int FORM_Consultation = 9;
        public static int FORM_Family_History = 10;
        public static int FORM_MOH_257_Face_Page = 11;
        public static int FORM_MOH_257_ARV_Therpay = 12;
        public static int FORM_MOH_257_Visit_Summary = 13;
        public static int FORM_End_of_Followup = 14;
        public static int FORM_Child_Service_Enrollment = 15;
        public static int FORM_Child_Service_Discontinuation = 16;
        public static int FORM_MCH_Child_Followup = 17;
        public static int FORM_Immunization = 18;
        public static int FORM_Child_HEI_Outcomes = 19;
        public static int FORM_MCH_MS_Enrollment = 20;
        public static int FORM_MCH_Antenatal_Visit = 21;
        public static int FORM_MCH_Postnatal_Visit = 22;
        public static int FORM_Delivery = 23;
        public static int FORM_Infant_Feeding = 24;
        public static int FORM_Preventive_Services = 25;
        public static int FORM_MCH_MS_Discontinuation = 26;
        public static int FORM_TB_OI_Staging = 27;
        public static int FORM_TB_Enrollment = 28;
        public static int FORM_TB_Discontinuation = 29;
        public static int FORM_TB_Followup = 30;
        public static int FORM_ART = 31;
        public static int FORM_Stop_ART = 32;
        public static int FORM_Restart_ART = 33;
        public static int FORM_Personal_History = 34;
        public static int FORM_Drug_History = 35;
        public static int FORM_Lab_Order = 36;
        public static int FORM_Dispense_Drug = 37;
        public static int FORM_Hep_C_Tx = 38;
        public static int FORM_Lab_History = 39;
        #endregion

        #region Encounter Type
        public static int ET_TB_Screening = 1;
        public static int ET_HIV_Discontinue = 2;
        public static int ET_Consultation = 3;
        public static int ET_Lab_Result = 4;
        public static int ET_Registration = 5;
        public static int ET_Record_Vitals = 6;
        public static int ET_HIV_Enrollment = 7;
        public static int ET_HIV_Consultation = 8;
        public static int ET_MCH_Child_Enrollment = 9;
        public static int ET_MCH_Child_Consultation = 10;
        public static int ET_MCH_Child_HEI_Exit = 11;
        public static int ET_MCH_Child_Immunization = 12;
        public static int ET_MCH_Child_Discontinue = 13;
        public static int ET_MCH_Mother_Enrollment = 14;
        public static int ET_MCH_Mother_Consultation = 15;
        public static int ET_MCH_Mother_Discontinue = 16;
        public static int ET_TB_Enrollment = 17;
        public static int ET_TB_Discontinue = 18;
        public static int ET_TB_FU = 19;
        public static int ET_ART = 20;
        public static int ET_Stop_ART = 21;
        public static int ET_Restart_ART = 22;
        public static int ET_Lab_Order = 23;
        public static int ET_Drug_Dispensing = 24;
        public static int ET_Regimen_Order = 25;
        #endregion

        #region Prophylaxis IPT, CPT
        public static int Drug_IPT = 78280;
        public static int Drug_CPT = 105281;
        public static int Route_Oral = 160240;
        public static int Dose_mg = 161553;
        public static int Frequency_OD = 160862;
        #endregion

        #region Order Type
        public static int OT_Drug_Order = 2;
        #endregion

        #region Drug Order Route
        public static int DO_Oral = 160240;
        #endregion
    }
}
