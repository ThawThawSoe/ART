using NLog;
using OfficeOpenXml;
using OpenMRSLite.DAL;
using OpenMRSLite.Dialogs;
using OpenMRSLite.Models.Local;
using OpenMRSLite.Models.OpenMRS;
using Org.BouncyCastle.Ocsp;
using SQLite;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace OpenMRSLite.Helpers.OpenMRS
{
    public class OpenMRSImporter
    {
        string LuhnString = "34679ACDEFGHJKLMNPRTUVWXY";
        ExportDialog gui;
        private static Logger logger = LogManager.GetCurrentClassLogger();

        public OpenMRSImporter(ExportDialog owner)
        {
            this.gui = owner;
        }
        public void ImportFromLocalStorage()
        {
            Task.Run(() =>
            {
                logger.Info("Starting export to ReachCare...");
                var ld = LocalDb.Instance.db;
                try
                {
                    var siteName = ld.Table<Models.Local.ConfigurationModel>().Where(x => x.ConfigName == GlobalVars.SiteName).Select(x => x.ConfigValue).FirstOrDefault();

                    var allPatients = ld.Table<Models.Local.PatientModel>().ToList();
                    var allVisits = ld.Table<Models.Local.VisitModel>().ToList();
                    var allHistories = ld.Table<ArtHistoryModel>().ToList();
                    var allFamilies = ld.Table<Models.Local.FamilyHistoryModel>().ToList();
                    var allLabs = ld.Table<LabHistoryModel>().ToList();
                    var allOutcomes = ld.Table<OutcomeModel>().ToList();
                    var allHepC = ld.Table<HepCModel>().ToList();                    

                    var totalPt = allPatients.Count();
                    var location_id = 0;
                    var openMRSBaseID = 0;
                    var IdPrefix = "";
                    using (var od = new OpenMRSContext())
                    {
                        var location_values = od.GlobalProperty.Where(x => x.property == OpenMRSCodes.GP_Location)
                        .Select(x => x.property_value);
                        var location_value = location_values.FirstOrDefault();
                        location_id = int.Parse(location_value);

                        IdPrefix = od.GlobalProperty.Where(x => x.property == OpenMRSCodes.GP_IdPrefix)
                            .Select(x => x.property_value).FirstOrDefault();
                    }

                    int autoIDSeq = 1000;
                    
                    var pValue = 0;
                    Models.Local.VisitModel lastVisit = null;

                    gui.Dispatcher.Invoke(new Action(delegate ()
                    {
                        gui.pbar.Maximum = totalPt;
                        gui.lblProgress.Content = string.Format("{0}/{1}", 0, totalPt);
                    }));

                    foreach (var origin_patient in allPatients)
                    {
                        using (var od = new OpenMRSContext())
                        {
                            if (!string.IsNullOrEmpty(origin_patient.ArtId))
                                logger.Info("Importing Patient with ART Number : " + origin_patient.ArtId);
                            else
                                logger.Info("Importing Patient with INGO ID : " + origin_patient.IngoId);

                            od.Configuration.AutoDetectChangesEnabled = false;
                            
                            pValue++;
                            gui.Dispatcher.Invoke(new Action(delegate ()
                            {
                                gui.pbar.Value = pValue;
                                gui.lblProgress.Content = string.Format("{0}/{1}", pValue, totalPt);
                            }));

                            // check if exist for NAP ART number
                            if (origin_patient.ArtId != null && origin_patient.ArtId.Length > 0 &&
                                (od.PatientIdentifiers.Any(x => x.identifier_type == OpenMRSCodes.PIT_NAP_ART_Reg_Number &&
                                    x.identifier == origin_patient.ArtId && x.voided == false)))
                            {
                                logger.Info("Patient with ART Number : " + origin_patient.ArtId + " already existed in OpenMRS.");
                                continue;
                            }

                            if ((origin_patient.IngoId != null) && (origin_patient.IngoId.Length > 0) &&
                                (od.PatientIdentifiers.Any(x => x.identifier_type == OpenMRSCodes.PIT_INGO_ART_Reg_Number &&
                                    x.identifier == origin_patient.IngoId && x.voided == false)))
                            {
                                logger.Info("Patient with INGO ID : " + origin_patient.IngoId + " already existed in OpenMRS.");
                                continue;
                            }

                            var visits = allVisits.Where(x => x.PatientId == origin_patient.PatientId.Value && x.VisitDt < DateTime.Now)
                                .OrderBy(x => x.VisitDt).ToList();

                            if (visits.Count() == 0)
                            {
                                logger.Info("Patient ID : " + origin_patient.ArtId + " has no visit.");
                                continue;
                            }

                            #region Pt Demographics
                            var person = new PersonModel();
                            person.gender = origin_patient.Gender == 1 ? "M" : "F";
                            person.birthdate = origin_patient.DOB;
                            person.birthdate_estimated = true;
                            od.Persons.Add(person);
                            od.SaveChanges();

                            var personId = person.person_id;
                            openMRSBaseID = personId;
                            var personName = new PersonNameModel(personId, origin_patient.Name);
                            od.PersonNames.Add(personName);
                            od.SaveChanges();

                            var personAddress = new PersonAddressModel();
                            personAddress.person_id = person.person_id;
                            personAddress.address1 = origin_patient.Address;
                            personAddress.state_province = origin_patient.Region;
                            personAddress.county_district = origin_patient.Township;
                            od.PersonAddresses.Add(personAddress);
                            od.SaveChanges();

                            if (origin_patient.PatientPhoneNo != null && origin_patient.PatientPhoneNo.Length > 0)
                            {
                                var paPhone = new PersonAttributeModel();
                                paPhone.person_id = person.person_id;
                                paPhone.person_attribute_type_id = OpenMRSCodes.PAT_Telephone;
                                paPhone.value = origin_patient.PatientPhoneNo;
                                od.PersonAttributes.Add(paPhone);
                                od.SaveChanges();
                            }

                            if (origin_patient.SupporterName != null && origin_patient.SupporterName.Length > 0)
                            {
                                var paSupName = new PersonAttributeModel();
                                paSupName.person_id = person.person_id;
                                paSupName.person_attribute_type_id = OpenMRSCodes.PAT_Supporter_Name;
                                paSupName.value = origin_patient.SupporterName;
                                od.PersonAttributes.Add(paSupName);
                                od.SaveChanges();
                            }

                            if (origin_patient.SupporterPhoneNo != null && origin_patient.SupporterPhoneNo.Length > 0)
                            {
                                var paSupPhone = new PersonAttributeModel();
                                paSupPhone.person_id = person.person_id;
                                paSupPhone.person_attribute_type_id = OpenMRSCodes.PAT_Supporter_Contact;
                                paSupPhone.value = origin_patient.SupporterPhoneNo;
                                od.PersonAttributes.Add(paSupPhone);
                                od.SaveChanges();
                            }

                            if (origin_patient.HIVTestDt.HasValue)
                            {
                                var paHIVConfirm = new PersonAttributeModel();
                                paHIVConfirm.person_id = person.person_id;
                                paHIVConfirm.person_attribute_type_id = OpenMRSCodes.PAT_HIV_Confirmation;
                                paHIVConfirm.value = "Yes";
                                od.PersonAttributes.Add(paHIVConfirm);
                                od.SaveChanges();

                                var paHIVDt = new PersonAttributeModel();
                                paHIVDt.person_id = person.person_id;
                                paHIVDt.person_attribute_type_id = OpenMRSCodes.PAT_HIV_Confirm_Date;
                                paHIVDt.value = origin_patient.HIVTestDt.Value.ToString("dd-MMM-yyyy");
                                od.PersonAttributes.Add(paHIVDt);
                                od.SaveChanges();

                                var paHIVPlace = new PersonAttributeModel();
                                paHIVPlace.person_id = person.person_id;
                                paHIVPlace.person_attribute_type_id = OpenMRSCodes.PAT_HIV_Confirm_Place;
                                paHIVPlace.value = origin_patient.HIVTestPlace == null ? "" : origin_patient.HIVTestPlace;
                                od.PersonAttributes.Add(paHIVPlace);
                                od.SaveChanges();
                            }

                            if (!string.IsNullOrEmpty(origin_patient.NameOfPrevClinic))
                            {
                                var paPrevPlace = new PersonAttributeModel();
                                paPrevPlace.person_id = person.person_id;
                                paPrevPlace.person_attribute_type_id = OpenMRSCodes.PAT_Previous_Clinic_Name;
                                paPrevPlace.value = origin_patient.NameOfPrevClinic;
                                od.PersonAttributes.Add(paPrevPlace);
                                od.SaveChanges();
                            }

                            var patient = new Models.OpenMRS.PatientModel(personId);
                            od.Patients.Add(patient);
                            od.SaveChanges();

                            var ptOpenMRSID = new PatientIdentifierModel();
                            ptOpenMRSID.patient_id = person.person_id;
                            ptOpenMRSID.identifier_type = OpenMRSCodes.PIT_OpenMRS_ID;
                            ptOpenMRSID.identifier = generateOpenMRSId(openMRSBaseID);
                            ptOpenMRSID.location_id = location_id;
                            ptOpenMRSID.preferred = true;
                            od.PatientIdentifiers.Add(ptOpenMRSID);
                            od.SaveChanges();

                            var ptPatientID = new PatientIdentifierModel();
                            ptPatientID.patient_id = person.person_id;
                            ptPatientID.identifier_type = OpenMRSCodes.PIT_Patient_ID;
                            var rand = new Random();
                            ptPatientID.identifier = IdPrefix + DateTime.Now.ToString("yyMdHms") + autoIDSeq.ToString() +
                                "-" + rand.Next(0, 9).ToString();    // need to generate OpenMRS patient ID
                            ptPatientID.location_id = location_id;
                            od.PatientIdentifiers.Add(ptPatientID);
                            od.SaveChanges();

                            if (origin_patient.ArtId != null && origin_patient.ArtId.Length > 0)
                            {
                                var ptNapArt = new PatientIdentifierModel();
                                ptNapArt.patient_id = person.person_id;
                                ptNapArt.identifier_type = OpenMRSCodes.PIT_NAP_ART_Reg_Number;
                                ptNapArt.identifier = origin_patient.ArtId;
                                ptNapArt.location_id = location_id;
                                od.PatientIdentifiers.Add(ptNapArt);
                                od.SaveChanges();
                            }

                            if (origin_patient.IngoId != null && origin_patient.IngoId.Length > 0 && origin_patient.IngoName != null)
                            {
                                var ptIngoID = new PatientIdentifierModel();
                                ptIngoID.patient_id = person.person_id;
                                ptIngoID.identifier_type = OpenMRSCodes.PIT_INGO_ART_Reg_Number;
                                ptIngoID.identifier = origin_patient.IngoId;
                                ptIngoID.location_id = location_id;
                                od.PatientIdentifiers.Add(ptIngoID);
                                od.SaveChanges();

                                var ingoObs = new ObsModel();
                                ingoObs.person_id = person.person_id;
                                ingoObs.concept_id = OpenMRSConcepts.Obs_Ingo_Name;
                                ingoObs.obs_datetime = DateTime.Now;
                                ingoObs.location_id = location_id;
                                ingoObs.value_coded = int.Parse(origin_patient.IngoName);
                                od.Obs.Add(ingoObs);
                                od.SaveChanges();
                            }
                            #endregion 

                            Models.OpenMRS.VisitModel preVisit = null;

                            #region Outcome
                            var outcomes = allOutcomes.Where(x => x.PatientId == origin_patient.PatientId.Value).OrderBy(x => x.OutcomeReportDt).ToList();
                            OutcomeModel lastOutcome = null;
                            if (outcomes.Count > 0)
                                lastOutcome = outcomes.Last();
                            #endregion

                            // Patient Details Table                            
                            var pt_details = new PatientDetailModel(origin_patient);
                            pt_details.patient_id = personId;

                            var origin_hepc = allHepC.FirstOrDefault(x => x.PatientId == origin_patient.PatientId.Value);
                            int? cVisit = null;

                            // init values
                            bool onART = false;
                            bool isStart = false;

                            // Current Patient HIV Program ID
                            //int CurrentHIVProgramId = 0;
                            // Current Patient ART Program ID
                            //int CurrentArtProgramId = 0;

                            // Previous Drug Encounter for Regimen Change
                            int PrevDrugEntId = 0;

                            // Previous Drug Order ID
                            int prevDrugOrderId = 0;
                            int prevDrugOrderId2 = 0;
                            int prevDrugOrderId3 = 0;
                            int prevDrugOrderId4 = 0;
                            int prevDrugOrderId5 = 0;

                            #region Visits
                            for (int i = 0; i < visits.Count; i++)
                            {
                                bool re_entry = false;
                                Models.Local.VisitModel prev_Visit = null;
                                Models.Local.VisitModel next_Visit = null;
                                var org_Visit = visits[i];
                                if (i != 0)
                                    prev_Visit = visits[i - 1]; // for first, prev_Visit is null
                                if (i < (visits.Count - 1))
                                    next_Visit = visits[i + 1];

                                // skip visit after death
                                if (lastOutcome != null && (lastOutcome.OutcomeType == GlobalVars.EOF_Death) 
                                    && lastOutcome.OutcomeReportDt.HasValue && lastOutcome.OutcomeReportDt.Value.Date < org_Visit.VisitDt.Date)
                                    continue;

                                var totalDays = Math.Abs((org_Visit.NextVisitDt - org_Visit.VisitDt).Days);
                                var entryDt = org_Visit.VisitDt;

                                var destVisit = new Models.OpenMRS.VisitModel();
                                destVisit.patient_id = person.person_id;
                                destVisit.visit_type_id = OpenMRSCodes.VISIT_FU;
                                destVisit.date_started = org_Visit.VisitDt;
                                destVisit.date_stopped = org_Visit.VisitDt.AddHours(20);
                                destVisit.location_id = location_id;
                                od.Visits.Add(destVisit);
                                od.SaveChanges();

                                int? visitId = destVisit.visit_id;

                                var attrVisit = new VisitAttributeModel(visitId);
                                od.VisitAttributes.Add(attrVisit);
                                od.SaveChanges();

                                #region First Visit
                                bool isContinueFromArtHistory = false;
                                string enrollmentStr = null;

                                // first visit
                                if (preVisit == null)
                                {
                                    // Enroll to HIV Program
                                    pt_details.enroll_date = org_Visit.VisitDt;
                                    if (pt_details.art_received_type != null && org_Visit.ArtDrugCombined != null)
                                        pt_details.art_continue_date = org_Visit.VisitDt;

                                    var ptProgram = new PatientProgramModel();
                                    ptProgram.patient_id = person.person_id;
                                    ptProgram.program_id = OpenMRSCodes.PROGRAM_HIV;
                                    ptProgram.date_enrolled = entryDt;
                                    ptProgram.location_id = location_id;
                                    ptProgram.visit_id = destVisit.visit_id;
                                    od.PatientPrograms.Add(ptProgram);

                                    var hivEncounter = new EncounterModel();
                                    hivEncounter.patient_id = person.person_id;
                                    hivEncounter.encounter_type = OpenMRSCodes.ET_HIV_Enrollment;
                                    hivEncounter.form_id = OpenMRSCodes.FORM_HIV_Enrollment;
                                    hivEncounter.encounter_datetime = entryDt;
                                    hivEncounter.location_id = location_id;
                                    hivEncounter.visit_id = destVisit.visit_id;
                                    od.Encounters.Add(hivEncounter);
                                    od.SaveChanges();

                                    //CurrentHIVProgramId = ptProgram.patient_program_id;

                                    var hivEncounterPro = new EncounterProviderModel(hivEncounter.encounter_id);
                                    od.EncounterProviders.Add(hivEncounterPro);
                                    od.SaveChanges();

                                    if (origin_patient.EnrollmentStatus > 0)
                                    {
                                        var EnrollmentObs = new ObsModel();
                                        EnrollmentObs.person_id = person.person_id;
                                        EnrollmentObs.concept_id = OpenMRSConcepts.Obs_Enrollment_Status;
                                        EnrollmentObs.value_coded = GlobalVars.EnrollmentConceptDict[origin_patient.EnrollmentStatus];
                                        EnrollmentObs.obs_datetime = entryDt;
                                        EnrollmentObs.location_id = location_id;
                                        EnrollmentObs.value_datetime = DateTime.Now;
                                        EnrollmentObs.visit_id = destVisit.visit_id;
                                        if (!string.IsNullOrEmpty(origin_patient.EnrollmentOther))
                                            EnrollmentObs.value_text = origin_patient.EnrollmentOther;
                                        od.Obs.Add(EnrollmentObs);
                                        od.SaveChanges();
                                    }

                                    if (origin_patient.EntryPoint > 0)
                                    {
                                        var EntryPointObs = new ObsModel();
                                        EntryPointObs.person_id = person.person_id;
                                        EntryPointObs.concept_id = OpenMRSConcepts.Obs_EntryPoint;
                                        EntryPointObs.value_coded = GlobalVars.EntryPointConceptDict[origin_patient.EntryPoint];
                                        EntryPointObs.obs_datetime = entryDt;
                                        EntryPointObs.location_id = location_id;
                                        EntryPointObs.value_datetime = DateTime.Now;
                                        EntryPointObs.visit_id = destVisit.visit_id;
                                        if (origin_patient.EntryPointOther != null)
                                            EntryPointObs.value_text = origin_patient.EntryPointOther;
                                        od.Obs.Add(EntryPointObs);
                                        od.SaveChanges();
                                    }

                                    #region Personal History
                                    // Personal History
                                    var personalHistoryEncounter = new EncounterModel();
                                    personalHistoryEncounter.patient_id = person.person_id;
                                    personalHistoryEncounter.encounter_type = OpenMRSCodes.ET_HIV_Enrollment;
                                    personalHistoryEncounter.form_id = OpenMRSCodes.FORM_Personal_History;
                                    personalHistoryEncounter.encounter_datetime = entryDt;
                                    personalHistoryEncounter.location_id = location_id;
                                    personalHistoryEncounter.visit_id = destVisit.visit_id;
                                    od.Encounters.Add(personalHistoryEncounter);
                                    od.SaveChanges();
                                    var pHEPro = new EncounterProviderModel(personalHistoryEncounter.encounter_id);
                                    od.EncounterProviders.Add(pHEPro);
                                    od.SaveChanges();

                                    //Risk Factor
                                    if (origin_patient.RiskFactor > 0)
                                    {
                                        var riskFactorObs = new ObsModel();
                                        riskFactorObs.person_id = person.person_id;
                                        riskFactorObs.concept_id = OpenMRSConcepts.Obs_Hiv_RiskFactor;
                                        riskFactorObs.encounter_id = personalHistoryEncounter.encounter_id;
                                        riskFactorObs.obs_datetime = entryDt;
                                        riskFactorObs.location_id = location_id;
                                        riskFactorObs.value_coded = GlobalVars.RiskFactorConceptDict[origin_patient.RiskFactor];
                                        riskFactorObs.value_datetime = DateTime.Now;
                                        riskFactorObs.visit_id = destVisit.visit_id;
                                        od.Obs.Add(riskFactorObs);
                                        od.SaveChanges();
                                    }

                                    if (origin_patient.RiskFactor2 > 0)
                                    {
                                        var riskFactorObs2 = new ObsModel();
                                        riskFactorObs2.person_id = person.person_id;
                                        riskFactorObs2.concept_id = OpenMRSConcepts.Obs_Secondary_Hiv_RiskFactor;
                                        riskFactorObs2.encounter_id = personalHistoryEncounter.encounter_id;
                                        riskFactorObs2.obs_datetime = entryDt;
                                        riskFactorObs2.location_id = location_id;
                                        riskFactorObs2.value_coded = GlobalVars.RiskFactorConceptDict[origin_patient.RiskFactor2];
                                        riskFactorObs2.value_datetime = DateTime.Now;
                                        riskFactorObs2.visit_id = destVisit.visit_id;
                                        od.Obs.Add(riskFactorObs2);
                                        od.SaveChanges();
                                    }

                                    // Substitution Therapy
                                    var pwidSubObs = new ObsModel();
                                    pwidSubObs.person_id = person.person_id;
                                    pwidSubObs.concept_id = OpenMRSConcepts.Obs_IDU_sub;
                                    pwidSubObs.encounter_id = personalHistoryEncounter.encounter_id;
                                    pwidSubObs.obs_datetime = entryDt;
                                    pwidSubObs.location_id = location_id;
                                    pwidSubObs.visit_id = destVisit.visit_id;
                                    if (origin_patient.SubTherapy)
                                    {
                                        pwidSubObs.value_coded = OpenMRSConcepts.OV_Other;
                                        pwidSubObs.value_datetime = DateTime.Now;
                                    }
                                    else
                                    {
                                        pwidSubObs.value_coded = OpenMRSConcepts.OV_No;
                                        pwidSubObs.value_datetime = DateTime.Now;
                                    }
                                    od.Obs.Add(pwidSubObs);
                                    od.SaveChanges();

                                    // Literate
                                    var literateObs = new ObsModel(person.person_id, OpenMRSConcepts.Obs_Literate, personalHistoryEncounter.encounter_id,
                                        entryDt, location_id, destVisit.visit_id);
                                    literateObs.value_coded = origin_patient.Literate ? OpenMRSConcepts.OV_Yes : OpenMRSConcepts.OV_No;
                                    od.Obs.Add(literateObs);
                                    od.SaveChanges();

                                    // Employed
                                    var employedObs = new ObsModel(person.person_id, OpenMRSConcepts.Obs_Employed, personalHistoryEncounter.encounter_id,
                                        entryDt, location_id, destVisit.visit_id);
                                    employedObs.value_coded = origin_patient.Employed ? OpenMRSConcepts.OV_Yes : OpenMRSConcepts.OV_No;
                                    od.Obs.Add(employedObs);
                                    od.SaveChanges();

                                    // Alcoholism
                                    if (origin_patient.Alcoholism != 0 && GlobalVars.AlcoholismConceptDict.ContainsKey(origin_patient.Alcoholism))
                                    {
                                        var alcoholObs = new ObsModel(person.person_id, OpenMRSConcepts.Obs_Yes_Alcohol, personalHistoryEncounter.encounter_id,
                                            entryDt, location_id, destVisit.visit_id);
                                        alcoholObs.value_coded = GlobalVars.AlcoholismConceptDict[origin_patient.Alcoholism];
                                        od.Obs.Add(alcoholObs);
                                        od.SaveChanges();
                                    }

                                    // Monthly Income
                                    if (origin_patient.MonthlyIncome > 0)
                                    {
                                        var monthlyIncomeObs = new ObsModel(person.person_id, OpenMRSConcepts.Obs_Monthly_Income, personalHistoryEncounter.encounter_id,
                                            entryDt, location_id, destVisit.visit_id);
                                        monthlyIncomeObs.value_numeric = origin_patient.MonthlyIncome;
                                        od.Obs.Add(monthlyIncomeObs);
                                        od.SaveChanges();
                                    }
                                    #endregion

                                    #region Drug History
                                    var drugHistoryEnt = new EncounterModel(person.person_id, OpenMRSCodes.ET_HIV_Enrollment, entryDt, location_id, visitId, OpenMRSCodes.FORM_Drug_History);
                                    od.Encounters.Add(drugHistoryEnt);
                                    od.SaveChanges();
                                    var drugHistoryEntPro = new EncounterProviderModel(drugHistoryEnt.encounter_id);
                                    od.EncounterProviders.Add(drugHistoryEntPro);
                                    od.SaveChanges();

                                    var drugHistoryObs = new ObsModel(person.person_id, OpenMRSConcepts.Obs_Prev_ART, drugHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                    drugHistoryObs.value_coded = origin_patient.ArtBefore ? OpenMRSConcepts.OV_Yes : OpenMRSConcepts.OV_No;
                                    od.Obs.Add(drugHistoryObs);
                                    od.SaveChanges();

                                    var art_hists = allHistories.Where(x => x.PatientId == origin_patient.PatientId.Value).OrderBy(x => x.ArtStartDt).ToList();

                                    if (origin_patient.ArtBefore && art_hists.Count > 0)
                                    {
                                        bool typeNotSet = true;
                                        foreach (var hist in art_hists)
                                        {
                                            if (hist.ArtDrug == null || hist.ArtDrug.Trim().Length == 0)
                                                continue;

                                            if (origin_patient.ArtHistoryType > 0 && typeNotSet)
                                            {
                                                var typeObs = new ObsModel(personId, OpenMRSConcepts.Obs_Prev_ART_Type, drugHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                                typeObs.value_coded = GlobalVars.PrevARTTypeConceptDict[origin_patient.ArtHistoryType];
                                                od.Obs.Add(typeObs);
                                                typeNotSet = false;
                                            }

                                            ObsModel prevDrugExistObs = null;
                                            ObsModel regimenObs = null;
                                            ObsModel placeObs = null;
                                            ObsModel regimenStartObs = null;
                                            ObsModel regimenStopObs = null;

                                            if (!ARTRegimenHelper.ArtConceptDict.ContainsKey(hist.ArtDrug.Trim()))
                                            {
                                                var artList = hist.ArtDrug.Trim().Split('+');
                                                foreach(var art in artList)
                                                {
                                                    prevDrugExistObs = new ObsModel(personId, OpenMRSConcepts.Obs_Prev_ART_Exist, drugHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                                    od.Obs.Add(prevDrugExistObs);
                                                    od.SaveChanges();

                                                    if (hist.ArtPlace > 0)
                                                    {
                                                        placeObs = new ObsModel(personId, OpenMRSConcepts.Obs_Prev_ART_Place, drugHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                                        placeObs.value_coded = GlobalVars.PrevARTPlaceConceptDict[hist.ArtPlace];
                                                        placeObs.obs_group_id = prevDrugExistObs.obs_id;
                                                        od.Obs.Add(placeObs);
                                                    }

                                                    regimenObs = new ObsModel(personId, OpenMRSConcepts.Obs_Prev_ART_Regimen, drugHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                                    regimenObs.value_coded = ARTRegimenHelper.ArtConceptDict[art];
                                                    regimenObs.obs_group_id = prevDrugExistObs.obs_id;
                                                    od.Obs.Add(regimenObs);

                                                    // Get ART number from Reg Number
                                                    if (!hist.ArtStartDt.HasValue && !string.IsNullOrEmpty(origin_patient.ArtId))
                                                    {
                                                        regimenStartObs = new ObsModel(personId, OpenMRSConcepts.Obs_Prev_ART_Start_Date, drugHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                                        regimenStartObs.value_datetime = hist.ArtStartDt;
                                                        regimenStartObs.obs_group_id = prevDrugExistObs.obs_id;
                                                        od.Obs.Add(regimenStartObs);

                                                        var artYear = origin_patient.ArtId.Substring(origin_patient.ArtId.Length - 2);
                                                        hist.ArtStartDt = new DateTime(int.Parse("20" + artYear), 4, 1);
                                                    }
                                                    int totalMonths = 0;
                                                    if (hist.ArtEndDt.HasValue)
                                                    {
                                                        regimenStopObs = new ObsModel(personId, OpenMRSConcepts.Obs_Prev_ART_End_Date, drugHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                                        regimenStopObs.value_datetime = hist.ArtEndDt;
                                                        regimenStopObs.obs_group_id = prevDrugExistObs.obs_id;
                                                        od.Obs.Add(regimenStopObs);

                                                        totalMonths = Math.Abs((hist.ArtEndDt - hist.ArtStartDt).Value.Days) / 30;
                                                    }

                                                    var regimenDurationObs = new ObsModel(personId, OpenMRSConcepts.Obs_Prev_ART_Duration, drugHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                                    regimenDurationObs.value_numeric = totalMonths;
                                                    regimenDurationObs.obs_group_id = prevDrugExistObs.obs_id;
                                                    od.Obs.Add(regimenDurationObs);
                                                }
                                            }
                                            else
                                            {
                                                prevDrugExistObs = new ObsModel(personId, OpenMRSConcepts.Obs_Prev_ART_Exist, drugHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                                od.Obs.Add(prevDrugExistObs);
                                                od.SaveChanges();

                                                if (hist.ArtPlace > 0)
                                                {
                                                    placeObs = new ObsModel(personId, OpenMRSConcepts.Obs_Prev_ART_Place, drugHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                                    placeObs.value_coded = GlobalVars.PrevARTPlaceConceptDict[hist.ArtPlace];
                                                    placeObs.obs_group_id = prevDrugExistObs.obs_id;
                                                    od.Obs.Add(placeObs);
                                                }

                                                regimenStartObs = new ObsModel(personId, OpenMRSConcepts.Obs_Prev_ART_Start_Date, drugHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                                regimenStartObs.value_datetime = hist.ArtStartDt;
                                                regimenStartObs.obs_group_id = prevDrugExistObs.obs_id;
                                                od.Obs.Add(regimenStartObs);

                                                regimenStopObs = new ObsModel(personId, OpenMRSConcepts.Obs_Prev_ART_End_Date, drugHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                                regimenStopObs.value_datetime = hist.ArtEndDt;
                                                regimenStopObs.obs_group_id = prevDrugExistObs.obs_id;
                                                od.Obs.Add(regimenStopObs);

                                                regimenObs = new ObsModel(personId, OpenMRSConcepts.Obs_Prev_ART_Regimen, drugHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                                regimenObs.value_coded = ARTRegimenHelper.ArtConceptDict[hist.ArtDrug.Trim()];
                                                regimenObs.obs_group_id = prevDrugExistObs.obs_id;
                                                od.Obs.Add(regimenObs);

                                                // Get ART number from Reg Number
                                                if (!hist.ArtStartDt.HasValue && !string.IsNullOrEmpty(origin_patient.ArtId))
                                                {
                                                    var artYear = origin_patient.ArtId.Substring(origin_patient.ArtId.Length - 2);
                                                    hist.ArtStartDt = new DateTime(int.Parse("20" + artYear), 4, 1);
                                                }
                                                int totalMonths = 0;
                                                if (hist.ArtEndDt.HasValue)
                                                {
                                                    totalMonths = Math.Abs((hist.ArtEndDt - hist.ArtStartDt).Value.Days) / 30;
                                                }

                                                var regimenDurationObs = new ObsModel(personId, OpenMRSConcepts.Obs_Prev_ART_Duration, drugHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                                regimenDurationObs.value_numeric = totalMonths;
                                                regimenDurationObs.obs_group_id = prevDrugExistObs.obs_id;
                                                od.Obs.Add(regimenDurationObs);
                                            }
                                            
                                            if (hist.ArtEndDt.HasValue && hist.ArtEndDt.Value.AddDays(90) > org_Visit.VisitDt)    // within 3 months
                                                isContinueFromArtHistory = true;
                                            try
                                            {
                                                od.SaveChanges();
                                            }
                                            catch (Exception e)
                                            {
                                                Console.WriteLine(e.Message);
                                            }
                                        }

                                        var continueObs = new ObsModel(personId, OpenMRSConcepts.Obs_Prev_ART_Continue, drugHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                        continueObs.value_coded = isContinueFromArtHistory ? OpenMRSConcepts.OV_Yes : OpenMRSConcepts.OV_No;
                                        od.Obs.Add(continueObs);
                                        od.SaveChanges();
                                    }

                                    #endregion

                                    #region Family History
                                    var familyHistoryEnt = new EncounterModel(person.person_id, OpenMRSCodes.ET_Registration, entryDt, location_id, visitId, OpenMRSCodes.FORM_Family_History);
                                    od.Encounters.Add(familyHistoryEnt);
                                    od.SaveChanges();
                                    var familyHistoryEntPro = new EncounterProviderModel(familyHistoryEnt.encounter_id);
                                    od.EncounterProviders.Add(familyHistoryEntPro);
                                    od.SaveChanges();

                                    if (origin_patient.MaritalStatus > 0)
                                    {
                                        var martialStatusObs = new ObsModel(person.person_id, OpenMRSConcepts.Obs_Martial_Status, familyHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                        martialStatusObs.value_coded = GlobalVars.MaritalConceptDict[origin_patient.MaritalStatus];
                                        od.Obs.Add(martialStatusObs);
                                        od.SaveChanges();

                                        // Family Members
                                        var origin_fm = allFamilies.Where(x => x.PatientId == origin_patient.PatientId.Value).ToList();
                                        if (origin_patient.MaritalStatus != GlobalVars.MartialStatusSingle && origin_fm.Count > 0)
                                        {
                                            foreach (var ofm in origin_fm)
                                            {
                                                var famExistObs = new ObsModel(personId, OpenMRSConcepts.Obs_FH_Exist, familyHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                                od.Obs.Add(famExistObs);
                                                od.SaveChanges();

                                                var famName = new ObsModel(personId, OpenMRSConcepts.Obs_FH_Name, familyHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                                famName.value_text = ofm.Name;
                                                famName.obs_group_id = famExistObs.obs_id;
                                                od.Obs.Add(famName);

                                                var famAge = new ObsModel(personId, OpenMRSConcepts.Obs_FH_Age, familyHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                                famAge.value_numeric = ofm.Age;
                                                famAge.obs_group_id = famExistObs.obs_id;
                                                od.Obs.Add(famAge);
                                                var famAgeType = new ObsModel(personId, OpenMRSConcepts.Obs_FH_Age_Type, familyHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                                famAgeType.value_coded = OpenMRSConcepts.Obs_FH_Age_Type_Year;
                                                famAgeType.obs_group_id = famExistObs.obs_id;
                                                od.Obs.Add(famAgeType);

                                                var famGender = new ObsModel(personId, OpenMRSConcepts.Obs_FH_Gender, familyHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                                famGender.value_coded = ofm.Sex == 1 ? OpenMRSConcepts.Obs_FH_Gender_M : OpenMRSConcepts.Obs_FH_Gender_F;
                                                famGender.obs_group_id = famExistObs.obs_id;
                                                od.Obs.Add(famGender);

                                                if (ofm.HIVStatus > 0)
                                                {
                                                    var famHivStatus = new ObsModel(personId, OpenMRSConcepts.Obs_FH_HIV_Status, familyHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                                    famHivStatus.value_coded = GlobalVars.FamilyHivStatusConceptDict[ofm.HIVStatus];
                                                    famHivStatus.obs_group_id = famExistObs.obs_id;
                                                    od.Obs.Add(famHivStatus);
                                                }

                                                if (ofm.ARTStatus.HasValue)
                                                {
                                                    var famArtStatus = new ObsModel(personId, OpenMRSConcepts.Obs_FH_ART_Status, familyHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                                    famArtStatus.value_coded = ofm.ARTStatus.Value ? OpenMRSConcepts.OV_Yes : OpenMRSConcepts.OV_No;
                                                    famArtStatus.obs_group_id = famExistObs.obs_id;
                                                    od.Obs.Add(famArtStatus);
                                                }

                                                od.SaveChanges();
                                            }
                                        }
                                    }
                                    #endregion

                                    #region Lab History
                                    var origin_lhs = allLabs.Where(x => x.PatientId == origin_patient.PatientId.Value).OrderBy(x => x.ResultDt).ToList();
                                    if (origin_lhs.Count > 0)
                                    {
                                        var labHistoryEnt = new EncounterModel(person.person_id, OpenMRSCodes.ET_HIV_Enrollment, entryDt, location_id, visitId, OpenMRSCodes.FORM_Lab_History);
                                        od.Encounters.Add(labHistoryEnt);
                                        od.SaveChanges();
                                        var labHistoryEntPro = new EncounterProviderModel(labHistoryEnt.encounter_id);
                                        od.EncounterProviders.Add(labHistoryEntPro);
                                        od.SaveChanges();

                                        foreach(var lh in origin_lhs)
                                        {
                                            var labGroupObs = new ObsModel(personId, OpenMRSConcepts.Obs_LH_Group, labHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                            od.Obs.Add(labGroupObs);
                                            od.SaveChanges();
                                            var groupId = labGroupObs.obs_id;

                                            var labTestCat = lh.TestCategory.Contains("HIV") ? OpenMRSConcepts.Obs_LH_HIV_Virology : OpenMRSConcepts.Obs_LH_Immunology;
                                            var labTestName = GlobalVars.LabHistoryConceptDict[lh.TestName];
                                            var labTestCategoryObs = new ObsModel(personId, labTestCat, labHistoryEnt.encounter_id, entryDt, location_id, visitId, labTestName);
                                            labTestCategoryObs.obs_group_id = groupId;
                                            od.Obs.Add(labTestCategoryObs);
                                            od.SaveChanges();

                                            var labTestNameObs = new ObsModel(personId, labTestName, labHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                            if (lh.TestName.Contains("HIV"))
                                                labTestNameObs.value_coded = lh.Result == "Positive" ? OpenMRSConcepts.Obs_LH_Positive : OpenMRSConcepts.Obs_LH_Negative;
                                            else
                                                labTestNameObs.value_numeric = int.Parse(lh.Result);
                                            labTestNameObs.obs_group_id = groupId;
                                            od.Obs.Add(labTestNameObs);
                                            od.SaveChanges();

                                            var labResultDtObs = new ObsModel(personId, OpenMRSConcepts.Obs_LH_ResultDt, labHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                            labResultDtObs.value_datetime = lh.ResultDt;
                                            labResultDtObs.obs_group_id = groupId;
                                            od.Obs.Add(labResultDtObs);
                                            od.SaveChanges();

                                            var testingPlaceObs = new ObsModel(personId, OpenMRSConcepts.Obs_LH_Testing_Place, labHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                            testingPlaceObs.value_text = lh.TestingPlace;
                                            testingPlaceObs.obs_group_id = groupId;
                                            od.Obs.Add(testingPlaceObs);
                                            od.SaveChanges();

                                            var remarkObs = new ObsModel(personId, OpenMRSConcepts.Obs_LH_Remark, labHistoryEnt.encounter_id, entryDt, location_id, visitId);
                                            remarkObs.value_text = lh.Remark;
                                            remarkObs.obs_group_id = groupId;
                                            od.Obs.Add(remarkObs);
                                            od.SaveChanges();
                                        }
                                    }
                                    #endregion
                                }
                                /*else
                                {
                                    if (pt_details.art_continue_date == null && org_Visit.ArtDrugCombined != null)
                                        pt_details.art_continue_date = org_Visit.VisitDt;
                                }*/

                                #region HCV History
                                if (origin_hepc != null && origin_hepc.HepCVisitDate != null)
                                {
                                    if (origin_hepc.HepCVisitDate.Value.Date == entryDt.Date)
                                        cVisit = visitId;
                                }
                                #endregion

                                #endregion

                                #region In Case of LFU
                                if (prev_Visit != null)
                                {
                                    bool needLFU = false;
                                    var lfuDt = prev_Visit.NextVisitDt.Date.AddDays(GlobalVars.LFU_COUNT);
                                    if (org_Visit.VisitDt.Date > lfuDt)
                                        needLFU = true;
                                    
                                    foreach (var oc in outcomes)
                                    {
                                        var out_dt = oc.OutcomeReportDt.HasValue ? oc.OutcomeReportDt.Value : oc.OutcomeDt.Value;
                                        if (out_dt.Date > org_Visit.VisitDt.Date)
                                            continue;

                                        if (oc.OutcomeType == GlobalVars.EOF_TransferOut
                                            && out_dt.Date < org_Visit.VisitDt.Date
                                            && preVisit.date_started.Date <= out_dt.Date)
                                        {
                                            re_entry = true;
                                            if (prev_Visit.ArtDrugCount > 0)
                                            {
                                                enrollmentStr = "Re-entry";
                                            }

                                            needLFU = false;
                                            // Re-enroll HIV program
                                            var newPtProgram = new PatientProgramModel(personId, OpenMRSCodes.PROGRAM_HIV, org_Visit.VisitDt, location_id, visitId);
                                            od.PatientPrograms.Add(newPtProgram);
                                            od.SaveChanges();
                                            //CurrentHIVProgramId = newPtProgram.patient_program_id;

                                            var newHivEnt = new EncounterModel(personId, OpenMRSCodes.ET_HIV_Enrollment, org_Visit.VisitDt, location_id, visitId, OpenMRSCodes.FORM_HIV_Enrollment);
                                            od.Encounters.Add(newHivEnt);
                                            od.SaveChanges();

                                            var newHivEntPro = new EncounterProviderModel(newHivEnt.encounter_id);
                                            od.EncounterProviders.Add(newHivEntPro);
                                            od.SaveChanges();

                                            break;
                                        }
                                    }

                                    if (needLFU)
                                    {
                                        // stop HIV program
                                        var ptProgram = od.PatientPrograms.Where(x=> x.patient_id == personId && x.voided == false && x.date_enrolled < lfuDt
                                            && x.program_id == OpenMRSCodes.PROGRAM_HIV && x.date_completed == null).OrderBy(x=> x.date_enrolled).FirstOrDefault();
                                        ptProgram.date_completed = lfuDt;
                                        od.Entry(ptProgram).State = EntityState.Modified;
                                        od.SaveChanges();

                                        var lfuEnt = new EncounterModel(personId, OpenMRSCodes.ET_HIV_Discontinue, lfuDt, location_id, null);
                                        lfuEnt.form_id = OpenMRSCodes.FORM_End_of_Followup;
                                        od.Encounters.Add(lfuEnt);
                                        od.SaveChanges();

                                        var lfuEntPro = new EncounterProviderModel(lfuEnt.encounter_id);
                                        od.EncounterProviders.Add(lfuEntPro);
                                        od.SaveChanges();

                                        var eofLastDtObs = new ObsModel(personId, OpenMRSConcepts.Obs_EOF_LastVisit, lfuEnt.encounter_id, lfuDt, location_id, null);
                                        eofLastDtObs.value_datetime = prev_Visit.VisitDt;
                                        od.Obs.Add(eofLastDtObs);

                                        var eofLfuObs = new ObsModel(personId, OpenMRSConcepts.Obs_EOF_Reason, lfuEnt.encounter_id, lfuDt, location_id, null);
                                        eofLfuObs.value_coded = OpenMRSConcepts.Obs_EOF_Reason_LFU;
                                        od.Obs.Add(eofLfuObs);
                                        od.SaveChanges();

                                        // Re-enroll HIV program
                                        var newPtProgram = new PatientProgramModel(personId, OpenMRSCodes.PROGRAM_HIV, org_Visit.VisitDt, location_id, visitId);
                                        od.PatientPrograms.Add(newPtProgram);
                                        od.SaveChanges();
                                        //CurrentHIVProgramId = newPtProgram.patient_program_id;

                                        var newHivEnt = new EncounterModel(personId, OpenMRSCodes.ET_HIV_Enrollment, org_Visit.VisitDt, location_id, visitId, OpenMRSCodes.FORM_HIV_Enrollment);
                                        od.Encounters.Add(newHivEnt);
                                        od.SaveChanges();

                                        var newHivEntPro = new EncounterProviderModel(newHivEnt.encounter_id);
                                        od.EncounterProviders.Add(newHivEntPro);
                                        od.SaveChanges();

                                        logger.Info("LFU Patient ID : " + origin_patient.ArtId + " before " + org_Visit.VisitDt.ToString("dd-MMM-yyyy") + " visit");
                                        if(prev_Visit.ArtDrugCount > 0)
                                        {
                                            enrollmentStr = "LFU Restart"; 
                                        }
                                    }
                                }
                                #endregion

                                #region Normal Visit
                                FillRecordVitalForm(od, personId, visitId.Value, location_id, org_Visit, entryDt);

                                FillConsultationForm(od, personId, visitId.Value, location_id, org_Visit, entryDt);
                                
                                FillTbOiStagingForm(od, personId, visitId.Value, location_id, org_Visit, entryDt);

                                FillLabResults(od, personId, visitId.Value, location_id, org_Visit, entryDt);

                                FillOtherMedications(od, personId, visitId.Value, location_id, org_Visit, entryDt, prev_Visit);

                                #region Check Out
                                var nextVisitEnt = new EncounterModel(personId, OpenMRSCodes.ET_Consultation, entryDt, location_id, visitId);
                                od.Encounters.Add(nextVisitEnt);
                                od.SaveChanges();
                                var nextVisitEntPro = new EncounterProviderModel(nextVisitEnt.encounter_id);
                                od.EncounterProviders.Add(nextVisitEntPro);
                                od.SaveChanges();

                                var nextVisitObs = new ObsModel(personId, OpenMRSConcepts.Obs_Next_Visit_Dt, nextVisitEnt.encounter_id, entryDt, location_id, visitId);
                                nextVisitObs.value_datetime = org_Visit.NextVisitDt;
                                nextVisitObs.comments = "next apointment";
                                od.Obs.Add(nextVisitObs);
                                od.SaveChanges();
                                #endregion

                                #endregion

                                #region ART Drug
                                // Current Regimen Dose
                                pt_details.current_regimen_dose = org_Visit.ArtDosageCombined;
                                pt_details.status_update_date = org_Visit.VisitDt;

                                // ART Drug
                                // Pre-ART
                                if (org_Visit.ArtChangeType == GlobalVars.ART_PRE)
                                {

                                }
                                // Initiate
                                else if((org_Visit.ArtChangeType == GlobalVars.ART_Tx && !onART) ||
                                    (org_Visit.ArtChangeType == GlobalVars.ART_RESTART 
                                    || org_Visit.ArtChangeType == GlobalVars.ART_RESTART_SUB 
                                    || org_Visit.ArtChangeType == GlobalVars.ART_RESTART_SWITCH))
                                {
                                    /*// Continue after stop
                                    if (org_Visit.ArtChangeType == GlobalVars.ART_RESTART 
                                    || org_Visit.ArtChangeType == GlobalVars.ART_RESTART_SUB 
                                    || org_Visit.ArtChangeType == GlobalVars.ART_RESTART_SWITCH)
                                    {
                                        pt_details.art_continue_date = org_Visit.VisitDt;
                                    }*/

                                    // For First Initiate
                                    if (!isStart)
                                        if(origin_patient.ArtHistoryType == 2)
                                        {
                                            pt_details.art_continue_date = org_Visit.VisitDt;
                                            pt_details.current_regimen = org_Visit.ArtDrugCombined;
                                        }
                                        else {
                                            pt_details.initial_regimen = org_Visit.ArtDrugCombined;
                                            pt_details.art_start_date = org_Visit.VisitDt;
                                        }

                                    // Enroll ART Program
                                    var artProgram = new PatientProgramModel(personId, OpenMRSCodes.PROGRAM_ART, entryDt, location_id, visitId);
                                    od.PatientPrograms.Add(artProgram);
                                    od.SaveChanges();
                                    //CurrentArtProgramId = artProgram.patient_program_id;

                                    var initEnt = new EncounterModel(personId, OpenMRSCodes.ET_ART, entryDt, location_id, visitId, OpenMRSCodes.FORM_ART);
                                    od.Encounters.Add(initEnt);
                                    od.SaveChanges();
                                    var initEntPro = new EncounterProviderModel(initEnt.encounter_id);
                                    od.EncounterProviders.Add(initEntPro);
                                    od.SaveChanges();

                                    // Give ART
                                    var orderEnt = new EncounterModel(personId, OpenMRSCodes.ET_Regimen_Order, entryDt, location_id, visitId);
                                    od.Encounters.Add(orderEnt);
                                    od.SaveChanges();
                                    var orderEntPro = new EncounterProviderModel(orderEnt.encounter_id);
                                    od.EncounterProviders.Add(orderEntPro);
                                    od.SaveChanges();

                                    PrevDrugEntId = orderEnt.encounter_id;
                                    var drugFullName = org_Visit.ArtDrugCombined;
                                    var drugFullDosage = org_Visit.ArtDosageCombined;

                                    prevDrugOrderId = GiveARTDrug(od, personId, PrevDrugEntId, entryDt, org_Visit.ArtDrugName1, org_Visit.ArtDrugDose1, drugFullName, drugFullDosage, totalDays, visitId.Value, org_Visit.ArtLine, org_Visit.ArtChangeType, isContinueFromArtHistory);

                                    // If more than one drug
                                    if (org_Visit.ArtDrugName2 != null && org_Visit.ArtDrugName2.Length > 0)
                                        prevDrugOrderId2 = GiveARTDrug(od, personId, PrevDrugEntId, entryDt, org_Visit.ArtDrugName2, org_Visit.ArtDrugDose2, drugFullName, drugFullDosage, totalDays, visitId.Value, org_Visit.ArtLine, org_Visit.ArtChangeType, isContinueFromArtHistory);
                                    if (org_Visit.ArtDrugName3 != null && org_Visit.ArtDrugName3.Length > 0)
                                        prevDrugOrderId3 = GiveARTDrug(od, personId, PrevDrugEntId, entryDt, org_Visit.ArtDrugName3, org_Visit.ArtDrugDose3, drugFullName, drugFullDosage, totalDays, visitId.Value, org_Visit.ArtLine, org_Visit.ArtChangeType, isContinueFromArtHistory);
                                    if (org_Visit.ArtDrugName4 != null && org_Visit.ArtDrugName4.Length > 0)
                                        prevDrugOrderId4 = GiveARTDrug(od, personId, PrevDrugEntId, entryDt, org_Visit.ArtDrugName4, org_Visit.ArtDrugDose3, drugFullName, drugFullDosage, totalDays, visitId.Value, org_Visit.ArtLine, org_Visit.ArtChangeType, isContinueFromArtHistory);
                                    if (org_Visit.ArtDrugName5 != null && org_Visit.ArtDrugName5.Length > 0)
                                        prevDrugOrderId5 = GiveARTDrug(od, personId, PrevDrugEntId, entryDt, org_Visit.ArtDrugName5, org_Visit.ArtDrugDose3, drugFullName, drugFullDosage, totalDays, visitId.Value, org_Visit.ArtLine, org_Visit.ArtChangeType, isContinueFromArtHistory);

                                    isStart = true;
                                    onART = true;
                                }
                                // Continue
                                else if (org_Visit.ArtChangeType == GlobalVars.ART_Tx && onART)
                                {
                                    var drugFullName = org_Visit.ArtDrugCombined;
                                    var drugFullDosage = org_Visit.ArtDosageCombined;

                                    var doProcess = new DrugOrderProcessedModel(personId, prevDrugOrderId, org_Visit.ArtDrugDose1 + " mg", DoseWithUnit(drugFullDosage),
                                        1, OpenMRSCodes.DO_Oral, totalDays, drugFullName,
                                        GlobalVars.CONTINUE, GlobalVars.FirstLineART, entryDt, entryDt, true, totalDays, visitId.Value);
                                    if (org_Visit.ArtLine == 2)
                                        doProcess.type_of_regimen = GlobalVars.SecondLineART;
                                    else if (org_Visit.ArtLine == 3)
                                        doProcess.type_of_regimen = GlobalVars.ThirdLineART;

                                    od.DrugOrderProcess.Add(doProcess);
                                    od.SaveChanges();

                                    if (prevDrugOrderId2 > 0)
                                    {
                                        var doProcess2 = new DrugOrderProcessedModel(personId, prevDrugOrderId2, org_Visit.ArtDrugDose2 + " mg", DoseWithUnit(drugFullDosage),
                                            1, OpenMRSCodes.DO_Oral, totalDays, drugFullName,
                                        GlobalVars.CONTINUE, GlobalVars.FirstLineART, entryDt, entryDt, true, totalDays, visitId.Value);
                                        if (org_Visit.ArtLine == 2)
                                            doProcess.type_of_regimen = GlobalVars.SecondLineART;
                                        else if (org_Visit.ArtLine == 3)
                                            doProcess.type_of_regimen = GlobalVars.ThirdLineART;

                                        od.DrugOrderProcess.Add(doProcess2);
                                        od.SaveChanges();
                                    }

                                    if (prevDrugOrderId3 > 0)
                                    {
                                        var doProcess3 = new DrugOrderProcessedModel(personId, prevDrugOrderId3, org_Visit.ArtDrugDose3 + " mg", DoseWithUnit(drugFullDosage),
                                            1, OpenMRSCodes.DO_Oral, totalDays, drugFullName,
                                        GlobalVars.CONTINUE, GlobalVars.FirstLineART, entryDt, entryDt, true, totalDays, visitId.Value);
                                        if (org_Visit.ArtLine == 2)
                                            doProcess.type_of_regimen = GlobalVars.SecondLineART;
                                        else if (org_Visit.ArtLine == 3)
                                            doProcess.type_of_regimen = GlobalVars.ThirdLineART;

                                        od.DrugOrderProcess.Add(doProcess3);
                                        od.SaveChanges();
                                    }

                                    if (prevDrugOrderId4 > 0)
                                    {
                                        var doProcess4 = new DrugOrderProcessedModel(personId, prevDrugOrderId4, org_Visit.ArtDrugDose4 + " mg", DoseWithUnit(drugFullDosage),
                                            1, OpenMRSCodes.DO_Oral, totalDays, drugFullName,
                                        GlobalVars.CONTINUE, GlobalVars.FirstLineART, entryDt, entryDt, true, totalDays, visitId.Value);
                                        if (org_Visit.ArtLine == 2)
                                            doProcess.type_of_regimen = GlobalVars.SecondLineART;
                                        else if (org_Visit.ArtLine == 3)
                                            doProcess.type_of_regimen = GlobalVars.ThirdLineART;

                                        od.DrugOrderProcess.Add(doProcess4);
                                        od.SaveChanges();
                                    }

                                    if (prevDrugOrderId5 > 0)
                                    {
                                        var doProcess5 = new DrugOrderProcessedModel(personId, prevDrugOrderId5, org_Visit.ArtDrugDose5 + " mg", DoseWithUnit(drugFullDosage),
                                            1, OpenMRSCodes.DO_Oral, totalDays, drugFullName,
                                        GlobalVars.CONTINUE, GlobalVars.FirstLineART, entryDt, entryDt, true, totalDays, visitId.Value);
                                        if (org_Visit.ArtLine == 2)
                                            doProcess.type_of_regimen = GlobalVars.SecondLineART;
                                        else if (org_Visit.ArtLine == 3)
                                            doProcess.type_of_regimen = GlobalVars.ThirdLineART;

                                        od.DrugOrderProcess.Add(doProcess5);
                                        od.SaveChanges();
                                    }
                                    isStart = false;
                                }                                
                                else if (org_Visit.ArtChangeType == GlobalVars.ART_SUB 
                                || org_Visit.ArtChangeType == GlobalVars.ART_SWITCH 
                                || org_Visit.ArtChangeType == GlobalVars.ART_STOP)
                                {
                                    int artReason = org_Visit.ArtReason;
                                    if (org_Visit.ArtChangeType == GlobalVars.ART_SUB && !GlobalVars.ArtSubConceptDict.ContainsKey(artReason))
                                        artReason = 6; // Others
                                    else if (org_Visit.ArtChangeType == GlobalVars.ART_SWITCH && !GlobalVars.ArtSwitchConceptDict.ContainsKey(artReason))
                                        artReason = 1;
                                    else if (org_Visit.ArtChangeType == GlobalVars.ART_STOP && !GlobalVars.ArtStopConceptDict.ContainsKey(artReason))                                    
                                        artReason = 9;
                                    
                                    // discontinue all previous orders
                                    if (prevDrugOrderId > 0)
                                        DiscontinueARTDrug(od, prevDrugOrderId, entryDt, org_Visit.ArtChangeType, artReason);
                                    if (prevDrugOrderId2 > 0)
                                        DiscontinueARTDrug(od, prevDrugOrderId2, entryDt, org_Visit.ArtChangeType, artReason);
                                    if (prevDrugOrderId3 > 0)
                                        DiscontinueARTDrug(od, prevDrugOrderId3, entryDt, org_Visit.ArtChangeType, artReason);
                                    if (prevDrugOrderId4 > 0)
                                        DiscontinueARTDrug(od, prevDrugOrderId4, entryDt, org_Visit.ArtChangeType, artReason);
                                    if (prevDrugOrderId5 > 0)
                                        DiscontinueARTDrug(od, prevDrugOrderId5, entryDt, org_Visit.ArtChangeType, artReason);
                                    
                                    // reset
                                    prevDrugOrderId = 0;
                                    prevDrugOrderId2 = 0;
                                    prevDrugOrderId3 = 0;
                                    prevDrugOrderId4 = 0;
                                    prevDrugOrderId5 = 0;
                                    isStart = false;
                                }

                                if (org_Visit.ArtChangeType == GlobalVars.ART_SUB || org_Visit.ArtChangeType == GlobalVars.ART_SWITCH)
                                {
                                    // Give new ART
                                    var orderEnt = new EncounterModel(personId, OpenMRSCodes.ET_Regimen_Order, entryDt, location_id, visitId);
                                    od.Encounters.Add(orderEnt);
                                    od.SaveChanges();
                                    PrevDrugEntId = orderEnt.encounter_id;

                                    var orderEntPro = new EncounterProviderModel(PrevDrugEntId);
                                    od.EncounterProviders.Add(orderEntPro);
                                    od.SaveChanges();

                                    var drugFullName = org_Visit.ArtDrugCombined;
                                    var drugFullDosage = org_Visit.ArtDosageCombined;

                                    prevDrugOrderId = GiveARTDrug(od, personId, PrevDrugEntId, entryDt, org_Visit.ArtDrugName1, org_Visit.ArtDrugDose1, drugFullName, drugFullDosage, totalDays, visitId.Value, org_Visit.ArtLine, org_Visit.ArtChangeType, false);

                                    // If more than one drug
                                    if (org_Visit.ArtDrugName2 != null && org_Visit.ArtDrugName2.Length > 0)
                                        prevDrugOrderId2 = GiveARTDrug(od, personId, PrevDrugEntId, entryDt, org_Visit.ArtDrugName2, org_Visit.ArtDrugDose2, drugFullName, drugFullDosage, totalDays, visitId.Value, org_Visit.ArtLine, org_Visit.ArtChangeType, isContinueFromArtHistory);
                                    if (org_Visit.ArtDrugName3 != null && org_Visit.ArtDrugName3.Length > 0)
                                        prevDrugOrderId3 = GiveARTDrug(od, personId, PrevDrugEntId, entryDt, org_Visit.ArtDrugName3, org_Visit.ArtDrugDose3, drugFullName, drugFullDosage, totalDays, visitId.Value, org_Visit.ArtLine, org_Visit.ArtChangeType, isContinueFromArtHistory);
                                    if (org_Visit.ArtDrugName4 != null && org_Visit.ArtDrugName4.Length > 0)
                                        prevDrugOrderId4 = GiveARTDrug(od, personId, PrevDrugEntId, entryDt, org_Visit.ArtDrugName4, org_Visit.ArtDrugDose3, drugFullName, drugFullDosage, totalDays, visitId.Value, org_Visit.ArtLine, org_Visit.ArtChangeType, isContinueFromArtHistory);
                                    if (org_Visit.ArtDrugName5 != null && org_Visit.ArtDrugName5.Length > 0)
                                        prevDrugOrderId5 = GiveARTDrug(od, personId, PrevDrugEntId, entryDt, org_Visit.ArtDrugName5, org_Visit.ArtDrugDose3, drugFullName, drugFullDosage, totalDays, visitId.Value, org_Visit.ArtLine, org_Visit.ArtChangeType, isContinueFromArtHistory);
                                }
                                else if (org_Visit.ArtChangeType == GlobalVars.ART_STOP && onART)
                                {
                                    var currentProgram = od.PatientPrograms.Where(x => x.patient_id == personId && x.voided == false && x.date_enrolled < entryDt
                                            && x.program_id == OpenMRSCodes.PROGRAM_ART && x.date_completed == null).OrderBy(x => x.date_enrolled).FirstOrDefault();
                                    if (currentProgram != null)
                                    {
                                        currentProgram.date_completed = entryDt;
                                        od.Entry(currentProgram).State = EntityState.Modified;
                                    }

                                    var stopEnt = new EncounterModel(personId, OpenMRSCodes.ET_Stop_ART, entryDt, location_id, visitId, OpenMRSCodes.FORM_Stop_ART);
                                    od.Encounters.Add(stopEnt);
                                    od.SaveChanges();
                                    var stopEntPro = new EncounterProviderModel(stopEnt.encounter_id);
                                    od.EncounterProviders.Add(stopEntPro);
                                    od.SaveChanges();

                                    var stopObs = new ObsModel(personId, OpenMRSConcepts.Obs_Stop_ART, stopEnt.encounter_id, entryDt, location_id, visitId);
                                    od.Obs.Add(stopObs);
                                    od.SaveChanges();

                                    onART = false;

                                    pt_details.art_stop_date = org_Visit.VisitDt;
                                    if (GlobalVars.ArtStopReasonDict.ContainsKey(org_Visit.ArtReason))
                                        pt_details.art_stop_reason = GlobalVars.ArtStopReasonDict[org_Visit.ArtReason];
                                }
                                #endregion
                                                                
                                // Last action 
                                preVisit = destVisit;
                                lastVisit = org_Visit;
                                
                                OutcomeModel voutcome = null;
                                foreach (var oc in outcomes)
                                {
                                    var outDt = oc.OutcomeReportDt.HasValue ? oc.OutcomeReportDt.Value.Date : oc.OutcomeDt.Value.Date;
                                    if ((next_Visit != null && next_Visit.VisitDt.Date > outDt && outDt >= org_Visit.VisitDt) ||
                                        (next_Visit == null && outDt >= org_Visit.VisitDt))
                                    {
                                        voutcome = oc;
                                        break;
                                    }                                    
                                }

                                // update enrollment status
                                if (isStart)
                                {
                                    if (origin_patient.ArtHistoryType != 2)
                                        enrollmentStr = "New";
                                    else if (origin_patient.ArtHistoryType == 2)
                                        enrollmentStr = "Transfer in";
                                }

                                FillVisitDetail(od, personId, visitId.Value, org_Visit, siteName, isStart, onART, enrollmentStr, voutcome, re_entry);
                            }
                            #endregion

                            #region HepC History
                            if (cVisit != null) 
                            {
                                FillHepCForm(od, personId, cVisit, location_id, origin_hepc, origin_hepc.HepCVisitDate.Value, origin_patient.HepCTreatRegNo);
                            }
                            else if(origin_hepc != null && origin_hepc.HepCVisitDate != null)
                            {
                                FillHepCForm(od, personId, null, location_id, origin_hepc, origin_hepc.HepCVisitDate.Value, origin_patient.HepCTreatRegNo);
                            }
                            #endregion

                            #region End of Follow-up

                            if (outcomes.Count > 0)
                            {
                                foreach(var outcome in outcomes)
                                {
                                    if (outcome.OutcomeType == GlobalVars.EOF_TransferOut)
                                    {
                                        //var ptHIVProgram = od.PatientPrograms.FirstOrDefault(x => x.patient_program_id == CurrentHIVProgramId);
                                        PatientProgramModel ptHIVProgram = null;
                                        var outcomeDt = outcome.OutcomeReportDt.HasValue ? outcome.OutcomeReportDt.Value.Date : outcome.OutcomeDt;
                                        ptHIVProgram = od.PatientPrograms.Where(x => x.patient_id == personId && x.voided == false && x.date_enrolled < outcomeDt
                                            && x.program_id == OpenMRSCodes.PROGRAM_HIV && x.date_completed == null).OrderBy(x => x.date_enrolled).FirstOrDefault();
                                        if (ptHIVProgram == null)
                                        {
                                            logger.Info("Outcome before HIV program enroll error.", "OpenMRS Import Error");
                                            continue;
                                        }
                                        //CurrentHIVProgramId = ptHIVProgram.patient_program_id;
                                        if (preVisit != null && lastVisit != null)
                                        {
                                            var relatedVisit = visits.Where(x => outcomeDt.HasValue && x.VisitDt.Date == outcomeDt.Value.Date).FirstOrDefault();
                                            Models.OpenMRS.VisitModel relVisit= new Models.OpenMRS.VisitModel();
                                            if (relatedVisit == null)
                                            {
                                                relVisit = new Models.OpenMRS.VisitModel();
                                                relVisit.patient_id = person.person_id;
                                                relVisit.visit_type_id = OpenMRSCodes.VISIT_FU;
                                                relVisit.date_started = outcomeDt.Value;
                                                relVisit.date_stopped = outcomeDt.Value.AddHours(20);
                                                relVisit.location_id = location_id;
                                                od.Visits.Add(relVisit);
                                                od.SaveChanges();

                                                var attrVisit = new VisitAttributeModel(relVisit.visit_id);
                                                od.VisitAttributes.Add(attrVisit);
                                                od.SaveChanges();
                                                var local_v = lastVisit;
                                                local_v.VisitID = null;
                                                local_v.VisitDt = relVisit.date_started;
                                                
                                                FillVisitDetail(od, personId, relVisit.visit_id, local_v, null, isStart, onART, null, outcome, false);
                                            }
                                            else
                                            {
                                                var vts = od.Visits.Where(x => x.patient_id == personId && x.voided == false).ToList();
                                                foreach (var f in vts)
                                                {
                                                    if(f.date_started.Date == outcomeDt.Value.Date)
                                                    {
                                                        relVisit = f;
                                                        break;
                                                    }
                                                }
                                                //relVisit = od.Visits.Where(x => x.patient_id == personId && outcomeDt.HasValue && x.date_started.Date == outcomeDt.Value.Date && x.voided == false).FirstOrDefault();
                                            }
                                            
                                            ptHIVProgram.date_completed = relVisit.date_started;
                                            od.Entry(ptHIVProgram).State = EntityState.Modified;
                                            od.SaveChanges();

                                            var eofEnt = new EncounterModel(personId, OpenMRSCodes.ET_HIV_Discontinue, relVisit.date_started, location_id, relVisit.visit_id, OpenMRSCodes.FORM_End_of_Followup);
                                            od.Encounters.Add(eofEnt);
                                            od.SaveChanges();

                                            var eofEntPro = new EncounterProviderModel(eofEnt.encounter_id);
                                            od.EncounterProviders.Add(eofEntPro);
                                            od.SaveChanges();

                                            var eofReasonObs = new ObsModel(personId, OpenMRSConcepts.Obs_EOF_Reason, eofEnt.encounter_id, relVisit.date_started, location_id, relVisit.visit_id);
                                            eofReasonObs.value_coded = OpenMRSConcepts.Obs_EOF_Reason_Transfer_Out;
                                            od.Obs.Add(eofReasonObs);
                                            od.SaveChanges();

                                            var eofToutDtObs = new ObsModel(personId, OpenMRSConcepts.Obs_EOF_TOUT_Date, eofEnt.encounter_id, relVisit.date_started, location_id, relVisit.visit_id);
                                            eofToutDtObs.value_datetime = outcome.OutcomeDt;
                                            od.Obs.Add(eofToutDtObs);

                                            var eofToutClinicObs = new ObsModel(personId, OpenMRSConcepts.Obs_EOF_TOUT_Clinic, eofEnt.encounter_id, relVisit.date_started, location_id, relVisit.visit_id);
                                            eofToutClinicObs.value_text = origin_patient.NewClinic;
                                            od.Obs.Add(eofToutClinicObs);
                                            od.SaveChanges();
                                        }
                                    }
                                    else if (outcome.OutcomeType == GlobalVars.EOF_Death)
                                    {
                                        PatientProgramModel ptHIVProgram = null;
                                        var outcomeDt = outcome.OutcomeReportDt.HasValue ? outcome.OutcomeReportDt.Value.Date : outcome.OutcomeDt;
                                        ptHIVProgram = od.PatientPrograms.Where(x => x.patient_id == personId && x.voided == false && x.date_enrolled < outcomeDt
                                            && x.program_id == OpenMRSCodes.PROGRAM_HIV && x.date_completed == null).OrderBy(x => x.date_enrolled).FirstOrDefault();

                                        if (ptHIVProgram == null)
                                        {
                                            logger.Info("Outcome before HIV program enroll error.", "OpenMRS Import Error");
                                            continue;
                                        }
                                        //CurrentHIVProgramId = ptHIVProgram.patient_program_id;
                                        int? outcomeVid = null;
                                        var relatedVisit = visits.Where(x => outcomeDt.HasValue && x.VisitDt.Date == outcomeDt.Value.Date).FirstOrDefault();
                                        if(relatedVisit != null)
                                        {
                                            outcomeVid = preVisit.visit_id;
                                            outcomeDt = preVisit.date_started;
                                        }
                                        ptHIVProgram.date_completed = outcomeDt;
                                        od.Entry(ptHIVProgram).State = EntityState.Modified;
                                        od.SaveChanges();

                                        if (preVisit != null && lastVisit != null)
                                        {
                                            var eofEnt = new EncounterModel(personId, OpenMRSCodes.ET_HIV_Discontinue, outcomeDt.Value, location_id, outcomeVid, OpenMRSCodes.FORM_End_of_Followup);
                                            od.Encounters.Add(eofEnt);
                                            od.SaveChanges();

                                            var eofEntPro = new EncounterProviderModel(eofEnt.encounter_id);
                                            od.EncounterProviders.Add(eofEntPro);
                                            od.SaveChanges();

                                            var eofReasonObs = new ObsModel(personId, OpenMRSConcepts.Obs_EOF_Reason, eofEnt.encounter_id, outcomeDt.Value, location_id, outcomeVid);
                                            eofReasonObs.value_coded = OpenMRSConcepts.Obs_EOF_Reason_Death;

                                            od.Obs.Add(eofReasonObs);
                                            od.SaveChanges();

                                            var eofDeathDtObs = new ObsModel(personId, OpenMRSConcepts.Obs_EOF_Death_Date, eofEnt.encounter_id, outcomeDt.Value, location_id, outcomeVid);
                                            eofDeathDtObs.value_datetime = outcome.OutcomeDt;
                                            od.Obs.Add(eofDeathDtObs);

                                            person.dead = true;
                                            person.cause_of_death = GlobalVars.EOF_COD_UNKNOWN;
                                            od.SaveChanges();
                                        }
                                    }
                                }
                            }

                            // add to patient_details table
                            od.PatientDetails.Add(pt_details);
                            od.SaveChanges();

                            od.Configuration.AutoDetectChangesEnabled = true;
                        }
                        #endregion

                        // Increase counter
                        autoIDSeq++;
                        openMRSBaseID++;
                    }

                    using (var od = new OpenMRSContext())
                    {
                        var seq = od.IdGenerationSequences.FirstOrDefault(x => x.id == 1);
                        if (seq != null)
                        {
                            seq.next_sequence_value = openMRSBaseID + 5;
                            Console.WriteLine($"next_sequence_value : {seq.next_sequence_value}");
                            od.SaveChanges();
                        }
                    }
                        MessageBox.Show("All patients are exported to OpenMRS.", "OpenMRS Export");
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Ex :::::> "+ex.ToString());
                    logger.Info(ex.ToString(), "OpenMRS Import Error");
                    MessageBox.Show(ex.ToString(), "OpenMRS Import Error");
                }
                finally
                {
                    gui.Dispatcher.Invoke(new Action(delegate ()
                    {
                        gui.pbar.Visibility = System.Windows.Visibility.Hidden;
                        gui.lblProgress.Content = "";
                        gui.btnExportOpenMRS.IsEnabled = true;
                    }));
                }
            });
        }

        #region Import Exporting_Visits_Issues_Log
        /*
        public void ImportVisitsOnlyOld(string fileName)
        {
            string templatePath = "./Exporting_Visits_Issues_Log.xlsx";
            FileInfo fi = new FileInfo(templatePath);
            string root = @"C:\Lite_Logs\";
            if (!Directory.Exists(root))
            {
                _ = Directory.CreateDirectory(root);
            }
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            var source = new SQLiteConnection(fileName);
            try
            {
                var siteName = source.Table<Models.Local.ConfigurationModel>().Where(x => x.ConfigName == GlobalVars.SiteName).Select(x => x.ConfigValue).FirstOrDefault();
                if (siteName != null && siteName != string.Empty)
                {
                    string outfileName = string.Concat(root, string.Format("{0}_VisitsUpdate_Logs_{1}.xlsx", siteName, DateTime.Now.ToString("dd-MMM-yyyy HH-mm-ss")));
                    var allPatients = source.Table<Models.Local.PatientModel>().ToList();
                    var allVisits = source.Table<Models.Local.VisitModel>().ToList();
                    var allOutcomes = source.Table<Models.Local.OutcomeModel>().ToList();
                    var allLabs = source.Table<Models.Local.LabHistoryModel>().ToList();
                    var allHepC = source.Table<HepCModel>().ToList();

                    var totalPt = allPatients.Count;
                    var pValue = 0;

                    gui.Dispatcher.Invoke(new Action(delegate ()
                    {
                        gui.pbar.Visibility = Visibility.Visible;
                        gui.pbar.Maximum = totalPt;
                        gui.lblProgress.Content = string.Format("{0}/{1}", 0, totalPt);
                    }));

                    using (var od = new OpenMRSContext())
                    {
                        var location_value = od.GlobalProperty.Where(x => x.property == OpenMRSCodes.GP_Location).Select(x => x.property_value).FirstOrDefault();
                        var location_id = int.Parse(location_value);

                        var idList = od.PatientIdentifiers.Where(x => x.identifier_type == OpenMRSCodes.PIT_NAP_ART_Reg_Number && x.voided == false).ToList();

                        using (var p = new ExcelPackage(fi))
                        {
                            var wb = p.Workbook;
                            ExcelWorksheet lv = wb.Worksheets["OpenMRS Lite Logs"];
                            int startRow = 2;
                            int rowCount = 0;

                            foreach (var origin_patient in allPatients)
                            {
                                pValue++;
                                gui.Dispatcher.Invoke(new Action(delegate ()
                                {
                                    gui.pbar.Value = pValue;
                                    gui.lblProgress.Content = string.Format("{0}/{1}", pValue, totalPt);
                                }));

                                var outcomes = allOutcomes.Where(x => x.PatientId == origin_patient.PatientId).OrderBy(x => x.OutcomeDt).ToList();
                                if (!idList.Any(x => x.identifier_type == OpenMRSCodes.PIT_NAP_ART_Reg_Number && x.identifier == origin_patient.ArtId && x.voided == false))
                                {
                                    var r = rowCount + startRow;
                                    lv.Cells[r, 1].Value = rowCount + 1;
                                    lv.Cells[r, 2].Value = origin_patient.ArtId;
                                    lv.Cells[r, 3].Value = origin_patient.BlackBookId;
                                    lv.Cells[r, 4].Value = origin_patient.IngoId;
                                    lv.Cells[r, 5].Value = "Patient Not Found";
                                    rowCount++;
                                    continue;
                                }

                                var ptId = idList.First(x => x.identifier_type == OpenMRSCodes.PIT_NAP_ART_Reg_Number && x.identifier == origin_patient.ArtId && x.voided == false).patient_id;
                                var lastVisit = od.Visits.Where(x => x.voided == false && x.patient_id == ptId).OrderByDescending(x => x.date_started).First();
                                var visits = allVisits.Where(x => x.PatientId == origin_patient.PatientId).OrderBy(x => x.VisitDt).ToList();
                                bool wasReEntry = false;
                                for (int i = 0; i < visits.Count; i++)
                                {
                                    Models.Local.VisitModel prev_Visit = null;
                                    Models.Local.VisitModel next_Visit = null;
                                    var org_Visit = visits[i];
                                    if (i != 0)
                                        prev_Visit = visits[i - 1];
                                    if (i < (visits.Count - 1))
                                        next_Visit = visits[i + 1];

                                    if (org_Visit.VisitDt <= lastVisit.date_started)
                                        continue;

                                    var totalDays = Math.Abs((org_Visit.NextVisitDt - org_Visit.VisitDt).Days);
                                    var entryDt = org_Visit.VisitDt;

                                    #region Check In
                                    var destVisit = new Models.OpenMRS.VisitModel();
                                    destVisit.patient_id = ptId;
                                    destVisit.visit_type_id = OpenMRSCodes.VISIT_FU;
                                    destVisit.date_started = org_Visit.VisitDt;
                                    destVisit.date_stopped = org_Visit.VisitDt.AddHours(20);
                                    destVisit.location_id = location_id;
                                    od.Visits.Add(destVisit);
                                    od.SaveChanges();

                                    var visitId = destVisit.visit_id;
                                    //Console.WriteLine($"Adding Visit ::> {origin_patient.ArtId} : {ptId} : {visitId} : {org_Visit.VisitDt}");

                                    #endregion

                                    bool isStart = false;
                                    bool onART = false;
                                    FillRecordVitalForm(od, ptId, visitId, location_id, org_Visit, entryDt);
                                    FillConsultationForm(od, ptId, visitId, location_id, org_Visit, entryDt);
                                    FillLabResults(od, ptId, visitId, location_id, org_Visit, entryDt);
                                    FillARTDrug(od, ptId, visitId, location_id, org_Visit, entryDt, totalDays, out onART, out isStart);
                                    FillTbOiStagingForm(od, ptId, visitId, location_id, org_Visit, entryDt);
                                    FillOtherMedications(od, ptId, visitId, location_id, org_Visit, entryDt, prev_Visit);

                                    #region Check Out
                                    var nextVisitEnt = new EncounterModel(ptId, OpenMRSCodes.ET_Consultation, entryDt, location_id, visitId);
                                    od.Encounters.Add(nextVisitEnt);
                                    od.SaveChanges();
                                    var nextVisitEntPro = new EncounterProviderModel(nextVisitEnt.encounter_id);
                                    od.EncounterProviders.Add(nextVisitEntPro);
                                    od.SaveChanges();

                                    var nextVisitObs = new ObsModel(ptId, OpenMRSConcepts.Obs_Next_Visit_Dt, nextVisitEnt.encounter_id, entryDt, location_id, visitId);
                                    nextVisitObs.value_datetime = org_Visit.NextVisitDt;
                                    nextVisitObs.comments = "next apointment";
                                    od.Obs.Add(nextVisitObs);
                                    od.SaveChanges();
                                    OutcomeModel voutcome = null;
                                    foreach (var oc in outcomes)
                                    {
                                        if ((next_Visit != null && next_Visit.VisitDt > oc.OutcomeDt && oc.OutcomeDt >= org_Visit.VisitDt) ||
                                            (next_Visit == null && oc.OutcomeDt >= org_Visit.VisitDt))
                                        {
                                            voutcome = oc;
                                            break;
                                        }
                                    }
                                    string enrollmentStr = null;
                                    if (isStart)
                                    {
                                        if (origin_patient.ArtHistoryType != 2)
                                            enrollmentStr = "New";
                                        else if (origin_patient.ArtHistoryType == 2)
                                            enrollmentStr = "Transfer in";
                                    }

                                    FillVisitDetail(od, ptId, visitId, org_Visit, siteName, isStart, onART, enrollmentStr, voutcome, wasReEntry);
                                    #endregion
                                }
                            }
                            FileInfo newFi = new FileInfo(outfileName);
                            p.SaveAs(newFi);

                        }
                    }
                    MessageBox.Show("Visits are successfully updated!", "Visit Export");
                }
            }
            catch (Exception ex)
            {
                logger.Info(ex.ToString(), "Visit Export");
                MessageBox.Show(ex.ToString(), "Visit Export");
            }
            finally
            {
                gui.Dispatcher.Invoke(new Action(delegate ()
                {
                    gui.pbar.Visibility = System.Windows.Visibility.Hidden;
                    gui.lblProgress.Content = "";
                    gui.btnExportOpenMRSVisit.IsEnabled = true;
                }));
            }
        }


        
        public void ImportVisitsOnly(string fileName)
        {
            Task.Run(() =>
            {
                logger.Info("Starting visits-only update to OpenMRS...");

                string templatePath = "./Exporting_Visits_Issues_Log.xlsx";
                FileInfo fi = new FileInfo(templatePath);
                string root = @"C:\Lite_Logs\";
                if (!Directory.Exists(root))
                {
                    _ = Directory.CreateDirectory(root);
                }
                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

                try
                {
                    using (var source = new SQLiteConnection(fileName))
                    {
                        var siteName = source.Table<Models.Local.ConfigurationModel>()
                            .Where(x => x.ConfigName == GlobalVars.SiteName)
                            .Select(x => x.ConfigValue).FirstOrDefault();

                        if (string.IsNullOrEmpty(siteName))
                        {
                            logger.Info("Source database has no SiteName configured. Aborting.");
                            return;
                        }

                        string outfileName = string.Concat(root,
                            string.Format("{0}_VisitsUpdate_Logs_{1}.xlsx",
                                siteName, DateTime.Now.ToString("dd-MMM-yyyy HH-mm-ss")));

                        var allPatients = source.Table<Models.Local.PatientModel>().ToList();
                        var allVisits = source.Table<Models.Local.VisitModel>().ToList();
                        var allOutcomes = source.Table<Models.Local.OutcomeModel>().ToList();
                        //var allLabs = source.Table<Models.Local.LabHistoryModel>().ToList();

                        var totalPt = allPatients.Count;
                        var pValue = 0;

                        gui.Dispatcher.Invoke(new Action(delegate ()
                        {
                            gui.pbar.Visibility = Visibility.Visible;
                            gui.pbar.Maximum = totalPt;
                            gui.lblProgress.Content = string.Format("{0}/{1}", 0, totalPt);
                        }));

                        int location_id;
                        List<PatientDetailModel> allPtDetails = new List<PatientDetailModel>();
                        List<VisitDetailModel> allVisitDetails = new List<VisitDetailModel>();
                        List<PersonModel> allPersons = new List<PersonModel>();
                        using (var od = new OpenMRSContext())
                        {
                            var location_value = od.GlobalProperty
                                .Where(x => x.property == OpenMRSCodes.GP_Location)
                                .Select(x => x.property_value).FirstOrDefault();
                            location_id = int.Parse(location_value);

                            allPtDetails = od.PatientDetails.ToList();
                            allVisitDetails = od.VisitDetails.ToList();
                            allPersons = od.Persons.ToList();
                        }

                        using (var p = new ExcelPackage(fi))
                        {
                            var wb = p.Workbook;
                            ExcelWorksheet log = wb.Worksheets["OpenMRS Lite Logs"];
                            int startRow = 2;
                            int rowCount = 0;

                            foreach (var origin_patient in allPatients)
                            {
                                pValue++;
                                gui.Dispatcher.Invoke(new Action(delegate ()
                                {
                                    gui.pbar.Value = pValue;
                                    gui.lblProgress.Content = string.Format("{0}/{1}", pValue, totalPt);
                                }));

                                try
                                {
                                    using (var od = new OpenMRSContext())
                                    {
                                        od.Configuration.AutoDetectChangesEnabled = false;
                                        var pt_details = allPtDetails.FirstOrDefault(x =>
                                            x.art_id == origin_patient.ArtId);
                                        if (pt_details == null)
                                        {
                                            logger.Info("Patient not found in OpenMRS. ART Number: " + origin_patient.ArtId);
                                            var r = rowCount + startRow;
                                            log.Cells[r, 1].Value = rowCount + 1;
                                            log.Cells[r, 2].Value = origin_patient.ArtId;
                                            log.Cells[r, 3].Value = origin_patient.BlackBookId;
                                            log.Cells[r, 4].Value = origin_patient.IngoId;
                                            log.Cells[r, 5].Value = "Patient Not Found";
                                            rowCount++;
                                            continue;
                                        }
                                        var ptId = pt_details.patient_id;
                                        logger.Info("Updating visits for ART Number: " + origin_patient.ArtId + " (patient_id=" + ptId + ")");

                                        var latestVisit = allVisitDetails
                                            .Where(x => x.patient_id == ptId)
                                            .OrderByDescending(x => x.visit_date)
                                            .FirstOrDefault();

                                        if (latestVisit == null)
                                        {
                                            logger.Info("No existing OpenMRS visit for ART Number: " + origin_patient.ArtId + ". Skipped.");
                                            var r = rowCount + startRow;
                                            log.Cells[r, 1].Value = rowCount + 1;
                                            log.Cells[r, 2].Value = origin_patient.ArtId;
                                            log.Cells[r, 3].Value = origin_patient.BlackBookId;
                                            log.Cells[r, 4].Value = origin_patient.IngoId;
                                            log.Cells[r, 5].Value = "No existing visit in OpenMRS";
                                            rowCount++;
                                            continue;
                                        }

                                        var outcomes = allOutcomes
                                            .Where(x => x.PatientId == origin_patient.PatientId && x.OutcomeReportDt > latestVisit.visit_date)
                                            .OrderBy(x => x.OutcomeReportDt).ToList();

                                        var visits = allVisits
                                            .Where(x => x.PatientId == origin_patient.PatientId && x.VisitDt.Date > latestVisit.visit_date.Date)
                                            .OrderBy(x => x.VisitDt).ToList();
                                                                                
                                        Models.Local.VisitModel prev_Visit = allVisits.Where(x => x.PatientId == origin_patient.PatientId && x.VisitDt.Date < latestVisit.visit_date.Date)
                                            .OrderByDescending(x => x.VisitDt).FirstOrDefault();

                                        bool wasReEntry = false;
                                        bool onART = false;
                                        bool isStart = false;
                                        // Previous Drug Encounter for Regimen Change
                                        int PrevDrugEntId = 0;

                                        // Previous Drug Order ID
                                        int prevDrugOrderId = 0;
                                        int prevDrugOrderId2 = 0;
                                        int prevDrugOrderId3 = 0;
                                        int prevDrugOrderId4 = 0;
                                        int prevDrugOrderId5 = 0;

                                        Models.Local.VisitModel org_Visit = null;
                                        Models.Local.VisitModel next_Visit = null;

                                        for (int i = 0; i < visits.Count; i++)
                                        {
                                            bool re_entry = false;
                                            next_Visit = null;
                                            org_Visit = visits[i];
                                            if (i != 0)
                                                prev_Visit = visits[i - 1];
                                            if (i < (visits.Count - 1))
                                                next_Visit = visits[i + 1];

                                            if (org_Visit.VisitDt <= latestVisit.visit_date)
                                                continue;

                                            var entryDt = org_Visit.VisitDt;
                                            string enrollmentStr = null;
                                            bool isContinueFromArtHistory = false;

                                            var totalDays = Math.Abs((org_Visit.NextVisitDt - org_Visit.VisitDt).Days);
                                            
                                            
                                            #region Check In
                                            var destVisit = new Models.OpenMRS.VisitModel();
                                            destVisit.patient_id = ptId;
                                            destVisit.visit_type_id = OpenMRSCodes.VISIT_FU;
                                            destVisit.date_started = org_Visit.VisitDt;
                                            destVisit.date_stopped = org_Visit.VisitDt.AddHours(20);
                                            destVisit.location_id = location_id;
                                            od.Visits.Add(destVisit);
                                            od.SaveChanges();

                                            var visitId = destVisit.visit_id;
                                            #endregion
                                            
                                            #region In Case of LFU
                                            bool needLFU = false;
                                            var lfuDt = prev_Visit.NextVisitDt.Date.AddDays(GlobalVars.LFU_COUNT);
                                            if(i==0 && latestVisit.appointment_date.HasValue) lfuDt = latestVisit.appointment_date.Value.Date.AddDays(GlobalVars.LFU_COUNT);
                                            if (org_Visit.VisitDt.Date > lfuDt)
                                                needLFU = true;

                                            foreach (var oc in outcomes)
                                            {
                                                var out_dt = oc.OutcomeReportDt.HasValue ? oc.OutcomeReportDt.Value : oc.OutcomeDt.Value;
                                                if (out_dt.Date > org_Visit.VisitDt.Date)
                                                    continue;

                                                if (oc.OutcomeType == GlobalVars.EOF_TransferOut
                                                    && out_dt.Date < org_Visit.VisitDt.Date
                                                    && prev_Visit.VisitDt.Date <= out_dt.Date)
                                                {
                                                    re_entry = true;
                                                    if (prev_Visit.ArtDrugCount > 0)
                                                    {
                                                        enrollmentStr = "Re-entry";
                                                    }

                                                    needLFU = false;
                                                    // Re-enroll HIV program
                                                    var newPtProgram = new PatientProgramModel(ptId, OpenMRSCodes.PROGRAM_HIV, org_Visit.VisitDt, location_id, visitId);
                                                    od.PatientPrograms.Add(newPtProgram);
                                                    od.SaveChanges();
                                                    //CurrentHIVProgramId = newPtProgram.patient_program_id;

                                                    var newHivEnt = new EncounterModel(ptId, OpenMRSCodes.ET_HIV_Enrollment, org_Visit.VisitDt, location_id, visitId, OpenMRSCodes.FORM_HIV_Enrollment);
                                                    od.Encounters.Add(newHivEnt);
                                                    od.SaveChanges();

                                                    var newHivEntPro = new EncounterProviderModel(newHivEnt.encounter_id);
                                                    od.EncounterProviders.Add(newHivEntPro);
                                                    od.SaveChanges();

                                                    break;
                                                }
                                            }

                                            if (needLFU)
                                            {
                                                // stop HIV program
                                                var ptProgram = od.PatientPrograms.Where(x => x.patient_id == ptId && x.voided == false && x.date_enrolled < lfuDt
                                                    && x.program_id == OpenMRSCodes.PROGRAM_HIV && x.date_completed == null).OrderBy(x => x.date_enrolled).FirstOrDefault();
                                                ptProgram.date_completed = lfuDt;
                                                od.Entry(ptProgram).State = EntityState.Modified;
                                                od.SaveChanges();

                                                var lfuEnt = new EncounterModel(ptId, OpenMRSCodes.ET_HIV_Discontinue, lfuDt, location_id, null);
                                                lfuEnt.form_id = OpenMRSCodes.FORM_End_of_Followup;
                                                od.Encounters.Add(lfuEnt);
                                                od.SaveChanges();

                                                var lfuEntPro = new EncounterProviderModel(lfuEnt.encounter_id);
                                                od.EncounterProviders.Add(lfuEntPro);
                                                od.SaveChanges();

                                                var eofLastDtObs = new ObsModel(ptId, OpenMRSConcepts.Obs_EOF_LastVisit, lfuEnt.encounter_id, lfuDt, location_id, null);
                                                eofLastDtObs.value_datetime = prev_Visit.VisitDt;
                                                od.Obs.Add(eofLastDtObs);

                                                var eofLfuObs = new ObsModel(ptId, OpenMRSConcepts.Obs_EOF_Reason, lfuEnt.encounter_id, lfuDt, location_id, null);
                                                eofLfuObs.value_coded = OpenMRSConcepts.Obs_EOF_Reason_LFU;
                                                od.Obs.Add(eofLfuObs);
                                                od.SaveChanges();

                                                // Re-enroll HIV program
                                                var newPtProgram = new PatientProgramModel(ptId, OpenMRSCodes.PROGRAM_HIV, org_Visit.VisitDt, location_id, visitId);
                                                od.PatientPrograms.Add(newPtProgram);
                                                od.SaveChanges();
                                                //CurrentHIVProgramId = newPtProgram.patient_program_id;

                                                var newHivEnt = new EncounterModel(ptId, OpenMRSCodes.ET_HIV_Enrollment, org_Visit.VisitDt, location_id, visitId, OpenMRSCodes.FORM_HIV_Enrollment);
                                                od.Encounters.Add(newHivEnt);
                                                od.SaveChanges();

                                                var newHivEntPro = new EncounterProviderModel(newHivEnt.encounter_id);
                                                od.EncounterProviders.Add(newHivEntPro);
                                                od.SaveChanges();

                                                logger.Info("LFU Patient ID : " + origin_patient.ArtId + " before " + org_Visit.VisitDt.ToString("dd-MMM-yyyy") + " visit");
                                                if (prev_Visit.ArtDrugCount > 0)
                                                {
                                                    enrollmentStr = "LFU Restart";
                                                }
                                            }                                            
                                            #endregion

                                            FillRecordVitalForm(od, ptId, visitId, location_id, org_Visit, entryDt);
                                            FillConsultationForm(od, ptId, visitId, location_id, org_Visit, entryDt);
                                            FillLabResults(od, ptId, visitId, location_id, org_Visit, entryDt);
                                            FillTbOiStagingForm(od, ptId, visitId, location_id, org_Visit, entryDt);
                                            FillOtherMedications(od, ptId, visitId, location_id, org_Visit, entryDt, prev_Visit);

                                            //FillARTDrug(od, ptId, visitId, location_id, org_Visit, entryDt, totalDays, out onART, out isStart);
                                            #region ART Drug
                                            // need to check
                                            pt_details.current_regimen_dose = org_Visit.ArtDosageCombined;
                                            pt_details.status_update_date = org_Visit.VisitDt;

                                            // ART Drug
                                            // Pre-ART
                                            if (org_Visit.ArtChangeType == GlobalVars.ART_PRE)
                                            {

                                            }
                                            // Initiate
                                            else if ((org_Visit.ArtChangeType == GlobalVars.ART_Tx && !onART) ||
                                                (org_Visit.ArtChangeType == GlobalVars.ART_RESTART
                                                || org_Visit.ArtChangeType == GlobalVars.ART_RESTART_SUB
                                                || org_Visit.ArtChangeType == GlobalVars.ART_RESTART_SWITCH))
                                            {
                                                // For First Initiate
                                                if (!isStart)
                                                    if (origin_patient.ArtHistoryType == 2)
                                                    {
                                                        pt_details.art_continue_date = org_Visit.VisitDt;
                                                        pt_details.current_regimen = org_Visit.ArtDrugCombined;
                                                    }
                                                    else
                                                    {
                                                        pt_details.initial_regimen = org_Visit.ArtDrugCombined;
                                                        pt_details.art_start_date = org_Visit.VisitDt;
                                                    }

                                                // Enroll ART Program
                                                var artProgram = new PatientProgramModel(ptId, OpenMRSCodes.PROGRAM_ART, entryDt, location_id, visitId);
                                                od.PatientPrograms.Add(artProgram);
                                                od.SaveChanges();
                                                //CurrentArtProgramId = artProgram.patient_program_id;

                                                var initEnt = new EncounterModel(ptId, OpenMRSCodes.ET_ART, entryDt, location_id, visitId, OpenMRSCodes.FORM_ART);
                                                od.Encounters.Add(initEnt);
                                                od.SaveChanges();
                                                var initEntPro = new EncounterProviderModel(initEnt.encounter_id);
                                                od.EncounterProviders.Add(initEntPro);
                                                od.SaveChanges();

                                                // Give ART
                                                var orderEnt = new EncounterModel(ptId, OpenMRSCodes.ET_Regimen_Order, entryDt, location_id, visitId);
                                                od.Encounters.Add(orderEnt);
                                                od.SaveChanges();
                                                var orderEntPro = new EncounterProviderModel(orderEnt.encounter_id);
                                                od.EncounterProviders.Add(orderEntPro);
                                                od.SaveChanges();

                                                PrevDrugEntId = orderEnt.encounter_id;
                                                var drugFullName = org_Visit.ArtDrugCombined;
                                                var drugFullDosage = org_Visit.ArtDosageCombined;

                                                prevDrugOrderId = GiveARTDrug(od, ptId, PrevDrugEntId, entryDt, org_Visit.ArtDrugName1, org_Visit.ArtDrugDose1, drugFullName, drugFullDosage, totalDays, visitId, org_Visit.ArtLine, org_Visit.ArtChangeType, isContinueFromArtHistory);

                                                // If more than one drug
                                                if (org_Visit.ArtDrugName2 != null && org_Visit.ArtDrugName2.Length > 0)
                                                    prevDrugOrderId2 = GiveARTDrug(od, ptId, PrevDrugEntId, entryDt, org_Visit.ArtDrugName2, org_Visit.ArtDrugDose2, drugFullName, drugFullDosage, totalDays, visitId, org_Visit.ArtLine, org_Visit.ArtChangeType, isContinueFromArtHistory);
                                                if (org_Visit.ArtDrugName3 != null && org_Visit.ArtDrugName3.Length > 0)
                                                    prevDrugOrderId3 = GiveARTDrug(od, ptId, PrevDrugEntId, entryDt, org_Visit.ArtDrugName3, org_Visit.ArtDrugDose3, drugFullName, drugFullDosage, totalDays, visitId, org_Visit.ArtLine, org_Visit.ArtChangeType, isContinueFromArtHistory);
                                                if (org_Visit.ArtDrugName4 != null && org_Visit.ArtDrugName4.Length > 0)
                                                    prevDrugOrderId4 = GiveARTDrug(od, ptId, PrevDrugEntId, entryDt, org_Visit.ArtDrugName4, org_Visit.ArtDrugDose3, drugFullName, drugFullDosage, totalDays, visitId, org_Visit.ArtLine, org_Visit.ArtChangeType, isContinueFromArtHistory);
                                                if (org_Visit.ArtDrugName5 != null && org_Visit.ArtDrugName5.Length > 0)
                                                    prevDrugOrderId5 = GiveARTDrug(od, ptId, PrevDrugEntId, entryDt, org_Visit.ArtDrugName5, org_Visit.ArtDrugDose3, drugFullName, drugFullDosage, totalDays, visitId, org_Visit.ArtLine, org_Visit.ArtChangeType, isContinueFromArtHistory);

                                                isStart = true;
                                                onART = true;
                                            }
                                            // Continue
                                            else if (org_Visit.ArtChangeType == GlobalVars.ART_Tx && onART)
                                            {
                                                var drugFullName = org_Visit.ArtDrugCombined;
                                                var drugFullDosage = org_Visit.ArtDosageCombined;

                                                var doProcess = new DrugOrderProcessedModel(ptId, prevDrugOrderId, org_Visit.ArtDrugDose1 + " mg", DoseWithUnit(drugFullDosage),
                                                    1, OpenMRSCodes.DO_Oral, totalDays, drugFullName,
                                                    GlobalVars.CONTINUE, GlobalVars.FirstLineART, entryDt, entryDt, true, totalDays, visitId);
                                                if (org_Visit.ArtLine == 2)
                                                    doProcess.type_of_regimen = GlobalVars.SecondLineART;
                                                else if (org_Visit.ArtLine == 3)
                                                    doProcess.type_of_regimen = GlobalVars.ThirdLineART;

                                                od.DrugOrderProcess.Add(doProcess);
                                                od.SaveChanges();

                                                if (prevDrugOrderId2 > 0)
                                                {
                                                    var doProcess2 = new DrugOrderProcessedModel(ptId, prevDrugOrderId2, org_Visit.ArtDrugDose2 + " mg", DoseWithUnit(drugFullDosage),
                                                        1, OpenMRSCodes.DO_Oral, totalDays, drugFullName,
                                                    GlobalVars.CONTINUE, GlobalVars.FirstLineART, entryDt, entryDt, true, totalDays, visitId);
                                                    if (org_Visit.ArtLine == 2)
                                                        doProcess.type_of_regimen = GlobalVars.SecondLineART;
                                                    else if (org_Visit.ArtLine == 3)
                                                        doProcess.type_of_regimen = GlobalVars.ThirdLineART;

                                                    od.DrugOrderProcess.Add(doProcess2);
                                                    od.SaveChanges();
                                                }

                                                if (prevDrugOrderId3 > 0)
                                                {
                                                    var doProcess3 = new DrugOrderProcessedModel(ptId, prevDrugOrderId3, org_Visit.ArtDrugDose3 + " mg", DoseWithUnit(drugFullDosage),
                                                        1, OpenMRSCodes.DO_Oral, totalDays, drugFullName,
                                                    GlobalVars.CONTINUE, GlobalVars.FirstLineART, entryDt, entryDt, true, totalDays, visitId);
                                                    if (org_Visit.ArtLine == 2)
                                                        doProcess.type_of_regimen = GlobalVars.SecondLineART;
                                                    else if (org_Visit.ArtLine == 3)
                                                        doProcess.type_of_regimen = GlobalVars.ThirdLineART;

                                                    od.DrugOrderProcess.Add(doProcess3);
                                                    od.SaveChanges();
                                                }

                                                if (prevDrugOrderId4 > 0)
                                                {
                                                    var doProcess4 = new DrugOrderProcessedModel(ptId, prevDrugOrderId4, org_Visit.ArtDrugDose4 + " mg", DoseWithUnit(drugFullDosage),
                                                        1, OpenMRSCodes.DO_Oral, totalDays, drugFullName,
                                                    GlobalVars.CONTINUE, GlobalVars.FirstLineART, entryDt, entryDt, true, totalDays, visitId);
                                                    if (org_Visit.ArtLine == 2)
                                                        doProcess.type_of_regimen = GlobalVars.SecondLineART;
                                                    else if (org_Visit.ArtLine == 3)
                                                        doProcess.type_of_regimen = GlobalVars.ThirdLineART;

                                                    od.DrugOrderProcess.Add(doProcess4);
                                                    od.SaveChanges();
                                                }

                                                if (prevDrugOrderId5 > 0)
                                                {
                                                    var doProcess5 = new DrugOrderProcessedModel(ptId, prevDrugOrderId5, org_Visit.ArtDrugDose5 + " mg", DoseWithUnit(drugFullDosage),
                                                        1, OpenMRSCodes.DO_Oral, totalDays, drugFullName,
                                                    GlobalVars.CONTINUE, GlobalVars.FirstLineART, entryDt, entryDt, true, totalDays, visitId);
                                                    if (org_Visit.ArtLine == 2)
                                                        doProcess.type_of_regimen = GlobalVars.SecondLineART;
                                                    else if (org_Visit.ArtLine == 3)
                                                        doProcess.type_of_regimen = GlobalVars.ThirdLineART;

                                                    od.DrugOrderProcess.Add(doProcess5);
                                                    od.SaveChanges();
                                                }
                                                isStart = false;
                                            }
                                            else if (org_Visit.ArtChangeType == GlobalVars.ART_SUB
                                            || org_Visit.ArtChangeType == GlobalVars.ART_SWITCH
                                            || org_Visit.ArtChangeType == GlobalVars.ART_STOP)
                                            {
                                                int artReason = org_Visit.ArtReason;
                                                if (org_Visit.ArtChangeType == GlobalVars.ART_SUB && !GlobalVars.ArtSubConceptDict.ContainsKey(artReason))
                                                    artReason = 6; // Others
                                                else if (org_Visit.ArtChangeType == GlobalVars.ART_SWITCH && !GlobalVars.ArtSwitchConceptDict.ContainsKey(artReason))
                                                    artReason = 1;
                                                else if (org_Visit.ArtChangeType == GlobalVars.ART_STOP && !GlobalVars.ArtStopConceptDict.ContainsKey(artReason))
                                                    artReason = 9;

                                                // discontinue all previous orders
                                                if (prevDrugOrderId > 0)
                                                    DiscontinueARTDrug(od, prevDrugOrderId, entryDt, org_Visit.ArtChangeType, artReason);
                                                if (prevDrugOrderId2 > 0)
                                                    DiscontinueARTDrug(od, prevDrugOrderId2, entryDt, org_Visit.ArtChangeType, artReason);
                                                if (prevDrugOrderId3 > 0)
                                                    DiscontinueARTDrug(od, prevDrugOrderId3, entryDt, org_Visit.ArtChangeType, artReason);
                                                if (prevDrugOrderId4 > 0)
                                                    DiscontinueARTDrug(od, prevDrugOrderId4, entryDt, org_Visit.ArtChangeType, artReason);
                                                if (prevDrugOrderId5 > 0)
                                                    DiscontinueARTDrug(od, prevDrugOrderId5, entryDt, org_Visit.ArtChangeType, artReason);

                                                // reset
                                                prevDrugOrderId = 0;
                                                prevDrugOrderId2 = 0;
                                                prevDrugOrderId3 = 0;
                                                prevDrugOrderId4 = 0;
                                                prevDrugOrderId5 = 0;
                                                isStart = false;
                                            }

                                            if (org_Visit.ArtChangeType == GlobalVars.ART_SUB || org_Visit.ArtChangeType == GlobalVars.ART_SWITCH)
                                            {
                                                // Give new ART
                                                var orderEnt = new EncounterModel(ptId, OpenMRSCodes.ET_Regimen_Order, entryDt, location_id, visitId);
                                                od.Encounters.Add(orderEnt);
                                                od.SaveChanges();
                                                PrevDrugEntId = orderEnt.encounter_id;

                                                var orderEntPro = new EncounterProviderModel(PrevDrugEntId);
                                                od.EncounterProviders.Add(orderEntPro);
                                                od.SaveChanges();

                                                var drugFullName = org_Visit.ArtDrugCombined;
                                                var drugFullDosage = org_Visit.ArtDosageCombined;

                                                prevDrugOrderId = GiveARTDrug(od, ptId, PrevDrugEntId, entryDt, org_Visit.ArtDrugName1, org_Visit.ArtDrugDose1, drugFullName, drugFullDosage, totalDays, visitId, org_Visit.ArtLine, org_Visit.ArtChangeType, false);

                                                // If more than one drug
                                                if (org_Visit.ArtDrugName2 != null && org_Visit.ArtDrugName2.Length > 0)
                                                    prevDrugOrderId2 = GiveARTDrug(od, ptId, PrevDrugEntId, entryDt, org_Visit.ArtDrugName2, org_Visit.ArtDrugDose2, drugFullName, drugFullDosage, totalDays, visitId, org_Visit.ArtLine, org_Visit.ArtChangeType, isContinueFromArtHistory);
                                                if (org_Visit.ArtDrugName3 != null && org_Visit.ArtDrugName3.Length > 0)
                                                    prevDrugOrderId3 = GiveARTDrug(od, ptId, PrevDrugEntId, entryDt, org_Visit.ArtDrugName3, org_Visit.ArtDrugDose3, drugFullName, drugFullDosage, totalDays, visitId, org_Visit.ArtLine, org_Visit.ArtChangeType, isContinueFromArtHistory);
                                                if (org_Visit.ArtDrugName4 != null && org_Visit.ArtDrugName4.Length > 0)
                                                    prevDrugOrderId4 = GiveARTDrug(od, ptId, PrevDrugEntId, entryDt, org_Visit.ArtDrugName4, org_Visit.ArtDrugDose3, drugFullName, drugFullDosage, totalDays, visitId, org_Visit.ArtLine, org_Visit.ArtChangeType, isContinueFromArtHistory);
                                                if (org_Visit.ArtDrugName5 != null && org_Visit.ArtDrugName5.Length > 0)
                                                    prevDrugOrderId5 = GiveARTDrug(od, ptId, PrevDrugEntId, entryDt, org_Visit.ArtDrugName5, org_Visit.ArtDrugDose3, drugFullName, drugFullDosage, totalDays, visitId, org_Visit.ArtLine, org_Visit.ArtChangeType, isContinueFromArtHistory);
                                            }
                                            else if (org_Visit.ArtChangeType == GlobalVars.ART_STOP && onART)
                                            {
                                                var currentProgram = od.PatientPrograms.Where(x => x.patient_id == ptId && x.voided == false && x.date_enrolled < entryDt
                                                        && x.program_id == OpenMRSCodes.PROGRAM_ART && x.date_completed == null).OrderBy(x => x.date_enrolled).FirstOrDefault();
                                                if (currentProgram != null)
                                                {
                                                    currentProgram.date_completed = entryDt;
                                                    od.Entry(currentProgram).State = EntityState.Modified;
                                                }

                                                var stopEnt = new EncounterModel(ptId, OpenMRSCodes.ET_Stop_ART, entryDt, location_id, visitId, OpenMRSCodes.FORM_Stop_ART);
                                                od.Encounters.Add(stopEnt);
                                                od.SaveChanges();
                                                var stopEntPro = new EncounterProviderModel(stopEnt.encounter_id);
                                                od.EncounterProviders.Add(stopEntPro);
                                                od.SaveChanges();

                                                var stopObs = new ObsModel(ptId, OpenMRSConcepts.Obs_Stop_ART, stopEnt.encounter_id, entryDt, location_id, visitId);
                                                od.Obs.Add(stopObs);
                                                od.SaveChanges();

                                                onART = false;

                                                pt_details.art_stop_date = org_Visit.VisitDt;
                                                if (GlobalVars.ArtStopReasonDict.ContainsKey(org_Visit.ArtReason))
                                                    pt_details.art_stop_reason = GlobalVars.ArtStopReasonDict[org_Visit.ArtReason];
                                            }
                                            #endregion

                                            #region Check Out
                                            var nextVisitEnt = new EncounterModel(ptId, OpenMRSCodes.ET_Consultation, entryDt, location_id, visitId);
                                            od.Encounters.Add(nextVisitEnt);
                                            od.SaveChanges();
                                            var nextVisitEntPro = new EncounterProviderModel(nextVisitEnt.encounter_id);
                                            od.EncounterProviders.Add(nextVisitEntPro);
                                            od.SaveChanges();

                                            var nextVisitObs = new ObsModel(ptId, OpenMRSConcepts.Obs_Next_Visit_Dt, nextVisitEnt.encounter_id, entryDt, location_id, visitId);
                                            nextVisitObs.value_datetime = org_Visit.NextVisitDt;
                                            nextVisitObs.comments = "next apointment";
                                            od.Obs.Add(nextVisitObs);
                                            od.SaveChanges();
                                            #endregion

                                            OutcomeModel voutcome = null;
                                            foreach (var oc in outcomes)
                                            {
                                                var outDt = oc.OutcomeReportDt.HasValue ? oc.OutcomeReportDt.Value.Date : oc.OutcomeDt.Value.Date;
                                                if ((next_Visit != null && next_Visit.VisitDt.Date > outDt && outDt >= org_Visit.VisitDt) ||
                                                    (next_Visit == null && outDt >= org_Visit.VisitDt))
                                                {
                                                    voutcome = oc;
                                                    break;
                                                }
                                            }
                                            
                                            if (isStart)
                                            {
                                                if (origin_patient.ArtHistoryType != 2)
                                                    enrollmentStr = "New";
                                                else if (origin_patient.ArtHistoryType == 2)
                                                    enrollmentStr = "Transfer in";
                                            }
                                            FillVisitDetail(od, ptId, visitId, org_Visit, siteName, isStart, onART, enrollmentStr, voutcome, wasReEntry);
                                        }

                                        #region End of Follow-up

                                        if (outcomes.Count > 0)
                                        {
                                            foreach (var outcome in outcomes)
                                            {
                                                if (outcome.OutcomeType == GlobalVars.EOF_TransferOut)
                                                {
                                                    PatientProgramModel ptHIVProgram = null;
                                                    var outcomeDt = outcome.OutcomeReportDt.HasValue ? outcome.OutcomeReportDt.Value.Date : outcome.OutcomeDt;
                                                    ptHIVProgram = od.PatientPrograms.Where(x => x.patient_id == ptId && x.voided == false && x.date_enrolled < outcomeDt
                                                        && x.program_id == OpenMRSCodes.PROGRAM_HIV && x.date_completed == null).OrderBy(x => x.date_enrolled).FirstOrDefault();
                                                    if (ptHIVProgram == null)
                                                    {
                                                        logger.Info("Outcome before HIV program enroll error.", "OpenMRS Import Error");
                                                        continue;
                                                    }
                                                    
                                                    if (prev_Visit != null && org_Visit != null)
                                                    {
                                                        var relatedVisit = visits.Where(x => outcomeDt.HasValue && x.VisitDt.Date == outcomeDt.Value.Date).FirstOrDefault();
                                                        Models.OpenMRS.VisitModel relVisit = new Models.OpenMRS.VisitModel();
                                                        if (relatedVisit == null)
                                                        {
                                                            relVisit = new Models.OpenMRS.VisitModel();
                                                            relVisit.patient_id = ptId;
                                                            relVisit.visit_type_id = OpenMRSCodes.VISIT_FU;
                                                            relVisit.date_started = outcomeDt.Value;
                                                            relVisit.date_stopped = outcomeDt.Value.AddHours(20);
                                                            relVisit.location_id = location_id;
                                                            od.Visits.Add(relVisit);
                                                            od.SaveChanges();

                                                            var attrVisit = new VisitAttributeModel(relVisit.visit_id);
                                                            od.VisitAttributes.Add(attrVisit);
                                                            od.SaveChanges();
                                                            var local_v = org_Visit;
                                                            local_v.VisitID = null;
                                                            local_v.VisitDt = relVisit.date_started;

                                                            FillVisitDetail(od, ptId, relVisit.visit_id, local_v, null, isStart, onART, null, outcome, false);
                                                        }
                                                        else
                                                        {
                                                            var vts = od.Visits.Where(x => x.patient_id == ptId && x.voided == false).ToList();
                                                            foreach (var f in vts)
                                                            {
                                                                if (f.date_started.Date == outcomeDt.Value.Date)
                                                                {
                                                                    relVisit = f;
                                                                    break;
                                                                }
                                                            }
                                                        }

                                                        ptHIVProgram.date_completed = relVisit.date_started;
                                                        od.Entry(ptHIVProgram).State = EntityState.Modified;
                                                        od.SaveChanges();

                                                        var eofEnt = new EncounterModel(ptId, OpenMRSCodes.ET_HIV_Discontinue, relVisit.date_started, location_id, relVisit.visit_id, OpenMRSCodes.FORM_End_of_Followup);
                                                        od.Encounters.Add(eofEnt);
                                                        od.SaveChanges();

                                                        var eofEntPro = new EncounterProviderModel(eofEnt.encounter_id);
                                                        od.EncounterProviders.Add(eofEntPro);
                                                        od.SaveChanges();

                                                        var eofReasonObs = new ObsModel(ptId, OpenMRSConcepts.Obs_EOF_Reason, eofEnt.encounter_id, relVisit.date_started, location_id, relVisit.visit_id);
                                                        eofReasonObs.value_coded = OpenMRSConcepts.Obs_EOF_Reason_Transfer_Out;
                                                        od.Obs.Add(eofReasonObs);
                                                        od.SaveChanges();

                                                        var eofToutDtObs = new ObsModel(ptId, OpenMRSConcepts.Obs_EOF_TOUT_Date, eofEnt.encounter_id, relVisit.date_started, location_id, relVisit.visit_id);
                                                        eofToutDtObs.value_datetime = outcome.OutcomeDt;
                                                        od.Obs.Add(eofToutDtObs);

                                                        var eofToutClinicObs = new ObsModel(ptId, OpenMRSConcepts.Obs_EOF_TOUT_Clinic, eofEnt.encounter_id, relVisit.date_started, location_id, relVisit.visit_id);
                                                        eofToutClinicObs.value_text = origin_patient.NewClinic;
                                                        od.Obs.Add(eofToutClinicObs);
                                                        od.SaveChanges();
                                                    }
                                                }
                                                else if (outcome.OutcomeType == GlobalVars.EOF_Death)
                                                {
                                                    var person = od.Persons.Where(x => x.person_id == ptId && x.voided == false).FirstOrDefault();
                                                    var preVisit = od.Visits.Where(x => x.patient_id == ptId && x.date_started.Date < prev_Visit.VisitDt.Date).OrderByDescending(x => x.date_started).FirstOrDefault();
                                                    PatientProgramModel ptHIVProgram = null;
                                                    var outcomeDt = outcome.OutcomeReportDt.HasValue ? outcome.OutcomeReportDt.Value.Date : outcome.OutcomeDt;
                                                    ptHIVProgram = od.PatientPrograms.Where(x => x.patient_id == ptId && x.voided == false && x.date_enrolled < outcomeDt
                                                        && x.program_id == OpenMRSCodes.PROGRAM_HIV && x.date_completed == null).OrderBy(x => x.date_enrolled).FirstOrDefault();
                                                    if (ptHIVProgram == null)
                                                    {
                                                        logger.Info("Outcome before HIV program enroll error.", "OpenMRS Import Error");
                                                        continue;
                                                    }
                                                    
                                                    int? outcomeVid = null;
                                                    var relatedVisit = visits.Where(x => outcomeDt.HasValue && x.VisitDt.Date == outcomeDt.Value.Date).FirstOrDefault();
                                                    if (relatedVisit != null)
                                                    {
                                                        outcomeVid = preVisit.visit_id;
                                                        outcomeDt = preVisit.date_started;
                                                    }
                                                    ptHIVProgram.date_completed = outcomeDt;
                                                    od.Entry(ptHIVProgram).State = EntityState.Modified;
                                                    od.SaveChanges();

                                                    if (preVisit != null && org_Visit != null)
                                                    {
                                                        var eofEnt = new EncounterModel(ptId, OpenMRSCodes.ET_HIV_Discontinue, outcomeDt.Value, location_id, outcomeVid, OpenMRSCodes.FORM_End_of_Followup);
                                                        od.Encounters.Add(eofEnt);
                                                        od.SaveChanges();

                                                        var eofEntPro = new EncounterProviderModel(eofEnt.encounter_id);
                                                        od.EncounterProviders.Add(eofEntPro);
                                                        od.SaveChanges();

                                                        var eofReasonObs = new ObsModel(ptId, OpenMRSConcepts.Obs_EOF_Reason, eofEnt.encounter_id, outcomeDt.Value, location_id, outcomeVid);
                                                        eofReasonObs.value_coded = OpenMRSConcepts.Obs_EOF_Reason_Death;

                                                        od.Obs.Add(eofReasonObs);
                                                        od.SaveChanges();

                                                        var eofDeathDtObs = new ObsModel(ptId, OpenMRSConcepts.Obs_EOF_Death_Date, eofEnt.encounter_id, outcomeDt.Value, location_id, outcomeVid);
                                                        eofDeathDtObs.value_datetime = outcome.OutcomeDt;
                                                        od.Obs.Add(eofDeathDtObs);

                                                        person.dead = true;
                                                        person.cause_of_death = GlobalVars.EOF_COD_UNKNOWN;
                                                        od.SaveChanges();
                                                    }
                                                }
                                            }
                                        }
                                        #endregion
                                    }
                                }
                                catch (Exception exPt)
                                {
                                    logger.Error(exPt, "Failed to update visits for ART Number: " + origin_patient.ArtId);
                                    var r = rowCount + startRow;
                                    log.Cells[r, 1].Value = rowCount + 1;
                                    log.Cells[r, 2].Value = origin_patient.ArtId;
                                    log.Cells[r, 3].Value = origin_patient.BlackBookId;
                                    log.Cells[r, 4].Value = origin_patient.IngoId;
                                    log.Cells[r, 5].Value = "Error: " + exPt.Message;
                                    rowCount++;
                                }
                            }

                            FileInfo newFi = new FileInfo(outfileName);
                            p.SaveAs(newFi);
                        }

                        logger.Info("Visits-only update completed.");
                        gui.Dispatcher.Invoke(new Action(delegate ()
                        {
                            MessageBox.Show("Visits are successfully updated!", "Visit Export");
                        }));
                    } // dispose source connection
                }
                catch (Exception ex)
                {
                    logger.Error(ex, "Visit Export failed.");
                    gui.Dispatcher.Invoke(new Action(delegate ()
                    {
                        MessageBox.Show(ex.ToString(), "Visit Export");
                    }));
                }
                finally
                {
                    gui.Dispatcher.Invoke(new Action(delegate ()
                    {
                        gui.pbar.Visibility = System.Windows.Visibility.Hidden;
                        gui.lblProgress.Content = "";
                        gui.btnExportOpenMRSVisit.IsEnabled = true;
                    }));
                }
            });
        }
        */
        #endregion
        private void FillRecordVitalForm(OpenMRSContext od, int personId, int visitId, int location_id, Models.Local.VisitModel org_Visit, DateTime entryDt)
        {
            var consultEnt = new EncounterModel(personId, OpenMRSCodes.ET_Consultation, entryDt, location_id, visitId, OpenMRSCodes.FORM_Record_Vitals);
            od.Encounters.Add(consultEnt);
            od.SaveChanges();
            var consultEntPro = new EncounterProviderModel(consultEnt.encounter_id);
            od.EncounterProviders.Add(consultEntPro);
            od.SaveChanges();

            var heightObs = new ObsModel(personId, OpenMRSConcepts.Obs_Height, consultEnt.encounter_id, entryDt, location_id, visitId);
            heightObs.value_numeric = org_Visit.Height;
            od.Obs.Add(heightObs);
            od.SaveChanges();

            var wtObs = new ObsModel(personId, OpenMRSConcepts.Obs_Weight, consultEnt.encounter_id, entryDt, location_id, visitId);
            wtObs.value_numeric = org_Visit.Weight;
            od.Obs.Add(wtObs);
            od.SaveChanges();
        }
        private void FillConsultationForm(OpenMRSContext od, int personId, int visitId, int location_id, Models.Local.VisitModel org_Visit, DateTime entryDt)
        {
            if (org_Visit.ARTAdherence > 0)
            {
                // ART Adherence
                int adh = org_Visit.ARTAdherence;
                int totalDoses = 30;
                int missedDoses = 0;
                string value = ">95%";
                switch(adh)
                {
                    case 2:     // 80-95%
                        missedDoses = 3;
                        value = "80-95%";
                        break;
                    case 3:
                        missedDoses = 12;
                        value = "<80%";
                        break;
                }

                var adhEnt = new EncounterModel(personId, OpenMRSCodes.ET_Consultation, entryDt, location_id, visitId, OpenMRSCodes.FORM_Consultation);
                od.Encounters.Add(adhEnt);
                od.SaveChanges();
                var adhEntPro = new EncounterProviderModel(adhEnt.encounter_id);
                od.EncounterProviders.Add(adhEntPro);
                od.SaveChanges();

                var totalDosesObs = new ObsModel(personId, OpenMRSConcepts.Obs_Adh_NumberofDoses, adhEnt.encounter_id, entryDt, location_id, visitId);
                totalDosesObs.value_numeric = totalDoses;
                od.Obs.Add(totalDosesObs);
                od.SaveChanges();

                var missedDosesObs = new ObsModel(personId, OpenMRSConcepts.Obs_Adh_NumberofDoses_Missed, adhEnt.encounter_id, entryDt, location_id, visitId);
                missedDosesObs.value_numeric = missedDoses;
                od.Obs.Add(missedDosesObs);
                od.SaveChanges();

                var adhObs = new ObsModel(personId, OpenMRSConcepts.Obs_Adh_Percentage, adhEnt.encounter_id, entryDt, location_id, visitId);
                adhObs.value_text = value;
                od.Obs.Add(adhObs);
                od.SaveChanges();
            }            
        }
        private void FillTbOiStagingForm(OpenMRSContext od, int personId, int visitId, int location_id, Models.Local.VisitModel org_Visit, DateTime entryDt)
        {
            var tbEnt = new EncounterModel(personId, OpenMRSCodes.ET_Consultation, entryDt, location_id, visitId, OpenMRSCodes.FORM_TB_OI_Staging);
            od.Encounters.Add(tbEnt);
            od.SaveChanges();
            var tbEntPro = new EncounterProviderModel(tbEnt.encounter_id);
            od.EncounterProviders.Add(tbEntPro);
            od.SaveChanges();

            if (org_Visit.TBStatus == GlobalVars.TB_NoTB || org_Visit.TBStatus == GlobalVars.TB_TB)
            {
                var tbStatusObs = new ObsModel(personId, OpenMRSConcepts.Obs_TB_Status, tbEnt.encounter_id, entryDt, location_id, visitId);
                tbStatusObs.value_coded = org_Visit.TBStatus == GlobalVars.TB_TB ? OpenMRSConcepts.OV_Yes : OpenMRSConcepts.OV_No;
                od.Obs.Add(tbStatusObs);
                od.SaveChanges();

                if (org_Visit.TBStatus == GlobalVars.TB_TB)
                {
                    var mdrTbObs = new ObsModel(personId, OpenMRSConcepts.Obs_MDRTB_Status, tbEnt.encounter_id, entryDt, location_id, visitId);
                    mdrTbObs.value_coded = org_Visit.MdrTb ? OpenMRSConcepts.OV_Yes : OpenMRSConcepts.OV_No;
                    od.Obs.Add(mdrTbObs);
                    od.SaveChanges();

                    if (org_Visit.TbClassification > 0)
                    {
                        var tbClassObs = new ObsModel(personId, OpenMRSConcepts.Obs_TB_Classification, tbEnt.encounter_id, entryDt, location_id, visitId);
                        tbClassObs.value_coded = GlobalVars.TbClassificationConceptDict[org_Visit.TbClassification];
                        od.Obs.Add(tbClassObs);
                        od.SaveChanges();
                    }

                    if (org_Visit.TbDiagnosis > 0)
                    {
                        var tbDiagnosisObs = new ObsModel(personId, OpenMRSConcepts.Obs_TB_Diagnosis, tbEnt.encounter_id, entryDt, location_id, visitId);
                        tbDiagnosisObs.value_coded = GlobalVars.TbDiagnosisConcept[org_Visit.TbDiagnosis];
                        od.Obs.Add(tbDiagnosisObs);
                        od.SaveChanges();
                    }

                    if (org_Visit.TbDrugSensitivity > 0)
                    {
                        var tbDrugSenseObs = new ObsModel(personId, OpenMRSConcepts.Obs_TB_Drug_Sensitivity, tbEnt.encounter_id, entryDt, location_id, visitId);
                        tbDrugSenseObs.value_coded = GlobalVars.TbDrugSensitivityConceptDict[org_Visit.TbDrugSensitivity];
                        od.Obs.Add(tbDrugSenseObs);
                        od.SaveChanges();
                    }

                    if (org_Visit.TbRegimen > 0)
                    {
                        var tbRegimenObs = new ObsModel(personId, OpenMRSConcepts.Obs_TB_Regimen, tbEnt.encounter_id, entryDt, location_id, visitId);
                        tbRegimenObs.value_coded = GlobalVars.TbRegimenConceptDict[org_Visit.TbRegimen];
                        od.Obs.Add(tbRegimenObs);
                        od.SaveChanges();
                    }

                    if (org_Visit.TbTownship != null && org_Visit.TbTownship.Length > 0 && GlobalVars.TownshipsConceptDict.ContainsKey(org_Visit.TbTownship))
                    {
                        var tbTownshipObs = new ObsModel(personId, OpenMRSConcepts.Obs_Township, tbEnt.encounter_id, entryDt, location_id, visitId);
                        tbTownshipObs.value_coded = GlobalVars.TownshipsConceptDict[org_Visit.TbTownship];
                        od.Obs.Add(tbTownshipObs);
                        od.SaveChanges();
                    }

                    if (org_Visit.TbClinic != null && org_Visit.TbClinic.Length > 0)
                    {
                        var tbClinicObs = new ObsModel(personId, OpenMRSConcepts.Obs_TB_Clinic_Name, tbEnt.encounter_id, entryDt, location_id, visitId);
                        tbClinicObs.value_text = org_Visit.TbClinic;
                        od.Obs.Add(tbClinicObs);
                        od.SaveChanges();
                    }

                    if (org_Visit.TbNumber != null && org_Visit.TbNumber.Length > 0)
                    {
                        var tbNumberObs = new ObsModel(personId, OpenMRSConcepts.Obs_TB_Number, tbEnt.encounter_id, entryDt, location_id, visitId);
                        tbNumberObs.value_text = org_Visit.TbNumber;
                        od.Obs.Add(tbNumberObs);
                        od.SaveChanges();
                    }

                    if (org_Visit.TbStartDt.HasValue)
                    {
                        var tbStartDtObs = new ObsModel(personId, OpenMRSConcepts.Obs_TB_StartDt, tbEnt.encounter_id, entryDt, location_id, visitId);
                        tbStartDtObs.value_datetime = org_Visit.TbStartDt.Value;
                        od.Obs.Add(tbStartDtObs);
                        od.SaveChanges();
                    }

                    if (org_Visit.TbStopDt.HasValue)
                    {
                        var tbStopDtObs = new ObsModel(personId, OpenMRSConcepts.Obs_TB_OutcomeDt, tbEnt.encounter_id, entryDt, location_id, visitId);
                        tbStopDtObs.value_datetime = org_Visit.TbStopDt.Value;
                        od.Obs.Add(tbStopDtObs);
                        od.SaveChanges();
                    }

                    if (org_Visit.TbOutcome > 0)
                    {
                        var tbOutcomeObs = new ObsModel(personId, OpenMRSConcepts.Obs_TB_Outcome, tbEnt.encounter_id, entryDt, location_id, visitId);
                        tbOutcomeObs.value_coded = GlobalVars.TbOutcomeConceptDict[org_Visit.TbOutcome];
                        od.Obs.Add(tbOutcomeObs);
                        od.SaveChanges();
                    }
                }
                else if (org_Visit.TBStatus == GlobalVars.TB_NoTB)      // IPT
                {
                    if (org_Visit.TbScreening_Cough.HasValue && org_Visit.TbScreening_Cough.Value)
                    {
                        var tbScreeningObs = new ObsModel(personId, OpenMRSConcepts.Obs_TB_Screening, tbEnt.encounter_id, entryDt, location_id, visitId);
                        tbScreeningObs.value_coded = OpenMRSConcepts.Obs_TB_Screening_Cough;
                        od.Obs.Add(tbScreeningObs);
                        od.SaveChanges();
                    }

                    if (org_Visit.TbScreening_Fever.HasValue && org_Visit.TbScreening_Fever.Value)
                    {
                        var tbScreeningObs = new ObsModel(personId, OpenMRSConcepts.Obs_TB_Screening, tbEnt.encounter_id, entryDt, location_id, visitId);
                        tbScreeningObs.value_coded = OpenMRSConcepts.Obs_TB_Screening_Fever;
                        od.Obs.Add(tbScreeningObs);
                        od.SaveChanges();
                    }

                    if (org_Visit.TbScreening_NtSweat.HasValue && org_Visit.TbScreening_NtSweat.Value)
                    {
                        var tbScreeningObs = new ObsModel(personId, OpenMRSConcepts.Obs_TB_Screening, tbEnt.encounter_id, entryDt, location_id, visitId);
                        tbScreeningObs.value_coded = OpenMRSConcepts.Obs_TB_Screening_Night_Sweat;
                        od.Obs.Add(tbScreeningObs);
                        od.SaveChanges();
                    }

                    if (org_Visit.TbScreening_WtLoss.HasValue && org_Visit.TbScreening_WtLoss.Value)
                    {
                        var tbScreeningObs = new ObsModel(personId, OpenMRSConcepts.Obs_TB_Screening, tbEnt.encounter_id, entryDt, location_id, visitId);
                        tbScreeningObs.value_coded = OpenMRSConcepts.Obs_TB_Screening_Wt_loss;
                        od.Obs.Add(tbScreeningObs);
                        od.SaveChanges();
                    }

                    if (org_Visit.TbScreening_NoSign.HasValue && org_Visit.TbScreening_NoSign.Value)
                    {
                        var tbScreeningObs = new ObsModel(personId, OpenMRSConcepts.Obs_TB_Screening, tbEnt.encounter_id, entryDt, location_id, visitId);
                        tbScreeningObs.value_coded = OpenMRSConcepts.Obs_TB_Screening_None;
                        od.Obs.Add(tbScreeningObs);
                        od.SaveChanges();
                    }

                    if (org_Visit.ReferTB.HasValue)
                    {
                        var referTbObs = new ObsModel(personId, OpenMRSConcepts.Obs_TB_Screening_TB_Refer, tbEnt.encounter_id, entryDt, location_id, visitId);
                        referTbObs.value_coded = org_Visit.ReferTB.Value ? OpenMRSConcepts.OV_Yes : OpenMRSConcepts.OV_No;
                        od.Obs.Add(referTbObs);
                        od.SaveChanges();
                    }

                    if (org_Visit.IPTChildTBContact.HasValue)
                    {
                        var iptChild = new ObsModel(personId, OpenMRSConcepts.Obs_TB_Screening_TB_Contacts, tbEnt.encounter_id, entryDt, location_id, visitId);
                        iptChild.value_coded = org_Visit.IPTChildTBContact.Value ? OpenMRSConcepts.OV_Yes : OpenMRSConcepts.OV_No;
                        od.Obs.Add(iptChild);
                        od.SaveChanges();
                    }

                    if (org_Visit.IPT2Years.HasValue)
                    {
                        var ipt2YrObs = new ObsModel(personId, OpenMRSConcepts.Obs_IPT_Evaluated, tbEnt.encounter_id, entryDt, location_id, visitId);
                        ipt2YrObs.value_coded = org_Visit.IPT2Years.Value ? OpenMRSConcepts.OV_Yes : OpenMRSConcepts.OV_No;
                        od.Obs.Add(ipt2YrObs);
                        od.SaveChanges();
                    }

                    if (org_Visit.IPTLiverDisease.HasValue)
                    {
                        var iptChild = new ObsModel(personId, OpenMRSConcepts.Obs_TB_Screening_Liver, tbEnt.encounter_id, entryDt, location_id, visitId);
                        iptChild.value_coded = org_Visit.IPTLiverDisease.Value ? OpenMRSConcepts.OV_Yes : OpenMRSConcepts.OV_No;
                        od.Obs.Add(iptChild);
                        od.SaveChanges();
                    }

                    if (org_Visit.IPTEligible.HasValue)
                    {
                        var iptEligible = new ObsModel(personId, OpenMRSConcepts.Obs_IPT_Eligibility, tbEnt.encounter_id, entryDt, location_id, visitId);
                        iptEligible.value_coded = org_Visit.IPTEligible.Value ? OpenMRSConcepts.OV_Yes : OpenMRSConcepts.OV_No;
                        od.Obs.Add(iptEligible);
                        od.SaveChanges();
                    }

                    if (org_Visit.IPTDecision.HasValue)
                    {
                        var iptDecisionObs = new ObsModel(personId, OpenMRSConcepts.Obs_IPT_Decision, tbEnt.encounter_id, entryDt, location_id, visitId);
                        iptDecisionObs.value_coded = org_Visit.IPTDecision.Value ? OpenMRSConcepts.OV_Yes : OpenMRSConcepts.OV_No;
                        od.Obs.Add(iptDecisionObs);
                        od.SaveChanges();
                    }
                    
                    if (org_Visit.TptType == 1)
                    {
                        var tptTypeObs = new ObsModel(personId, OpenMRSConcepts.Obs_TPT_Type, tbEnt.encounter_id, entryDt, location_id, visitId);
                        tptTypeObs.value_coded = OpenMRSConcepts.Obs_IPT_Type;                       
                        od.Obs.Add(tptTypeObs);
                        od.SaveChanges();                      

                        // If IPT Yes
                        if (org_Visit.IPTDecision.Value & org_Visit.IPTOutcome > 0 && org_Visit.IPTOutcomeDt.HasValue)
                        {
                            var iptOutcomeObs = new ObsModel(personId, OpenMRSConcepts.Obs_IPT_Outcome, tbEnt.encounter_id, entryDt, location_id, visitId);
                            iptOutcomeObs.value_coded = GlobalVars.IptYesConceptDict[org_Visit.IPTOutcome];
                            od.Obs.Add(iptOutcomeObs);
                            od.SaveChanges();

                            var iptOutcomeDtObs = new ObsModel(personId, OpenMRSConcepts.Obs_IPT_Outcome_Dt, tbEnt.encounter_id, entryDt, location_id, visitId);
                            iptOutcomeDtObs.value_datetime = org_Visit.IPTOutcomeDt;
                            od.Obs.Add(iptOutcomeDtObs);
                            od.SaveChanges();
                        }
                        else if (org_Visit.IPTReason > 0)
                        {
                            var iptDecisionNo = new ObsModel(personId, OpenMRSConcepts.Obs_IPT_Decision_No, tbEnt.encounter_id, entryDt, location_id, visitId);
                            iptDecisionNo.value_coded = GlobalVars.IptNoConceptDict[org_Visit.IPTReason];
                            od.Obs.Add(iptDecisionNo);
                            od.SaveChanges();
                        }
                    }
                    if(org_Visit.TptType == 2)
                    {
                        var tptTypeObs = new ObsModel(personId, OpenMRSConcepts.Obs_TPT_Type, tbEnt.encounter_id, entryDt, location_id, visitId);
                        tptTypeObs.value_coded = OpenMRSConcepts.Obs_3HP_Type;
                        od.Obs.Add(tptTypeObs);
                        od.SaveChanges();

                        // If 3HP Yes 
                        if (org_Visit.IPTDecision.HasValue && org_Visit.IPTDecision.Value & org_Visit.IPTOutcome > 0 && org_Visit.IPTOutcomeDt.HasValue)
                        {

                            var threeHpOutcomeObs = new ObsModel(personId, OpenMRSConcepts.Obs_3HP_Outcome, tbEnt.encounter_id, entryDt, location_id, visitId);
                            threeHpOutcomeObs.value_coded = GlobalVars.Three3HPYesConceptDict[org_Visit.IPTOutcome];
                            od.Obs.Add(threeHpOutcomeObs);
                            od.SaveChanges();

                            var iptOutcomeDtObs = new ObsModel(personId, OpenMRSConcepts.Obs_IPT_Outcome_Dt, tbEnt.encounter_id, entryDt, location_id, visitId);
                            iptOutcomeDtObs.value_datetime = org_Visit.IPTOutcomeDt;
                            od.Obs.Add(iptOutcomeDtObs);
                            od.SaveChanges();
                        }
                        else if (org_Visit.IPTReason > 0)
                        {
                            var iptDecisionNo = new ObsModel(personId, OpenMRSConcepts.Obs_IPT_Decision_No, tbEnt.encounter_id, entryDt, location_id, visitId);
                            iptDecisionNo.value_coded = GlobalVars.IptNoConceptDict[org_Visit.IPTReason];
                            od.Obs.Add(iptDecisionNo);
                            od.SaveChanges();
                        }
                    }
                    
                    if (org_Visit.IPTStartDt.HasValue)
                    {
                        var iptStartObs = new ObsModel(personId, OpenMRSConcepts.Obs_IPT_Start_Dt, tbEnt.encounter_id, entryDt, location_id, visitId);
                        iptStartObs.value_datetime = org_Visit.IPTStartDt;
                        od.Obs.Add(iptStartObs);
                        od.SaveChanges();
                    }
                }
            }

            // OI
            if (org_Visit.TBStatus == GlobalVars.TB_TB || (org_Visit.OI != null && org_Visit.OI.Length > 0))
            {
                int count = 0;

                var oiObs = new ObsModel(personId, OpenMRSConcepts.Obs_OI_Status, tbEnt.encounter_id, entryDt, location_id, visitId);
                oiObs.value_coded = OpenMRSConcepts.OV_Yes;
                od.Obs.Add(oiObs);
                od.SaveChanges();

                if (org_Visit.TBStatus == GlobalVars.TB_TB)
                {
                    var oiGroupObs = new ObsModel(personId, OpenMRSConcepts.Obs_OI_Group, tbEnt.encounter_id, entryDt, location_id, visitId);
                    od.Obs.Add(oiGroupObs);
                    od.SaveChanges();

                    var oiTB = new ObsModel(personId, OpenMRSConcepts.Obs_OI_Infection, tbEnt.encounter_id, entryDt, location_id, visitId);
                    oiTB.value_coded = OpenMRSConcepts.Obs_OI_TB;
                    oiTB.obs_group_id = oiGroupObs.obs_id;
                    od.Obs.Add(oiTB);
                    od.SaveChanges();
                    count++;
                }

                if (org_Visit.OI != null && org_Visit.OI.Length > 0)
                {
                    var oiList = org_Visit.OI.Split(',');
                    foreach (var oi in oiList)
                    {
                        var oiGroupObs = new ObsModel(personId, OpenMRSConcepts.Obs_OI_Group, tbEnt.encounter_id, entryDt, location_id, visitId);
                        od.Obs.Add(oiGroupObs);
                        od.SaveChanges();

                        var oneOi = new ObsModel(personId, OpenMRSConcepts.Obs_OI_Infection, tbEnt.encounter_id, entryDt, location_id, visitId);
                        switch (oi)
                        {
                            case "OC":
                                oneOi.value_coded = OpenMRSConcepts.Obs_OI_Candidiasis;
                                break;
                            case "D":
                                oneOi.value_coded = OpenMRSConcepts.Obs_OI_Diarrhoea;
                                break;
                            case "M":
                                oneOi.value_coded = OpenMRSConcepts.Obs_OI_M;
                                break;
                            case "PCP":
                                oneOi.value_coded = OpenMRSConcepts.Obs_OI_PCP;
                                break;
                            case "CMV":
                                oneOi.value_coded = OpenMRSConcepts.Obs_OI_CMV;
                                break;
                            case "P":
                                oneOi.value_coded = OpenMRSConcepts.Obs_OI_P;
                                break;
                            case "Z":
                                oneOi.value_coded = OpenMRSConcepts.Obs_OI_Z;
                                break;
                            case "H":
                                oneOi.value_coded = OpenMRSConcepts.Obs_OI_H;
                                break;
                            case "T":
                                oneOi.value_coded = OpenMRSConcepts.Obs_OI_T;
                                break;
                            case "MDRTB":
                                oneOi.value_coded = OpenMRSConcepts.Obs_OI_MDR;
                                break;
                            case "ETB":
                                oneOi.value_coded = OpenMRSConcepts.Obs_OI_PTB;
                                break;
                            case "PTB":
                                oneOi.value_coded = OpenMRSConcepts.Obs_OI_TB;
                                break;
                            case "HIS":
                                oneOi.value_coded = OpenMRSConcepts.Obs_OI_HIS;
                                break;
                            case "OesC":
                                oneOi.value_coded = OpenMRSConcepts.Obs_OI_OesC;
                                break;
                            case "PGL":
                                oneOi.value_coded = OpenMRSConcepts.Obs_OI_PGL;
                                break;
                            case "PPE":
                                oneOi.value_coded = OpenMRSConcepts.Obs_OI_PPE;
                                break;
                            case "S":
                                oneOi.value_coded = OpenMRSConcepts.Obs_OI_S;
                                break;
                            case "SD":
                                oneOi.value_coded = OpenMRSConcepts.Obs_OI_SD;
                                break;
                            case "W":
                                oneOi.value_coded = OpenMRSConcepts.Obs_OI_W;
                                break;
                            case "Other":
                                oneOi.value_coded = OpenMRSConcepts.OV_Other;
                                break;
                        }
                        oneOi.obs_group_id = oiGroupObs.obs_id;
                        od.Obs.Add(oneOi);

                        if (!string.IsNullOrEmpty(org_Visit.OiOther))
                        {
                            var oneOiOther = new ObsModel(personId, OpenMRSConcepts.Obs_OI_Infection_Other, tbEnt.encounter_id, entryDt, location_id, visitId);
                            oneOiOther.obs_group_id = oiGroupObs.obs_id;
                            od.Obs.Add(oneOiOther);
                        }

                        od.SaveChanges();
                        count++;
                    }
                }

                var oiCountObs = new ObsModel(personId, OpenMRSConcepts.Obs_OI_Count, tbEnt.encounter_id, entryDt, location_id, visitId);
                oiCountObs.value_numeric = count;
                od.Obs.Add(oiCountObs);
                od.SaveChanges();
            }

            // WHO Staging
            if (org_Visit.WHOStage > 0)
            {
                var whoStageObs = new ObsModel(personId, OpenMRSConcepts.Obs_WHO_Stage, tbEnt.encounter_id, entryDt, location_id, visitId);
                whoStageObs.value_coded = GlobalVars.WhoStagingConceptDict[org_Visit.WHOStage];
                od.Obs.Add(whoStageObs);
                od.SaveChanges();
            }           

            // Performance scale, always A
            var perfObs = new ObsModel(personId, OpenMRSConcepts.Obs_Performance_Scale, tbEnt.encounter_id, entryDt, location_id, visitId);
            perfObs.value_coded = GlobalVars.PerformanceConceptDict[1];
            od.Obs.Add(perfObs);
            od.SaveChanges();
        }
        private void FillLabResults(OpenMRSContext od, int personId, int visitId, int location_id, Models.Local.VisitModel org_Visit, DateTime entryDt)
        {
            if (org_Visit.ALT.HasValue || org_Visit.AST.HasValue || org_Visit.CD4.HasValue || org_Visit.Cr.HasValue || org_Visit.VL.HasValue || org_Visit.HBV.HasValue || org_Visit.HCV.HasValue)
            {
                var labEnt = new EncounterModel(personId, OpenMRSCodes.ET_Lab_Order, entryDt, location_id, visitId, OpenMRSCodes.FORM_Lab_Order);
                od.Encounters.Add(labEnt);
                od.SaveChanges();
                var labEntPro = new EncounterProviderModel(labEnt.encounter_id);
                od.EncounterProviders.Add(labEntPro);
                od.SaveChanges();

                var resultEnt = new EncounterModel(personId, OpenMRSCodes.ET_Lab_Result, entryDt, location_id, visitId);
                od.Encounters.Add(resultEnt);
                od.SaveChanges();

                if (org_Visit.ALT.HasValue)
                {
                    var altObs = new ObsModel(personId, OpenMRSConcepts.Obs_Lab_Order, labEnt.encounter_id, entryDt, location_id, visitId, OpenMRSConcepts.Obs_Lab_ALT);
                    od.Obs.Add(altObs);
                    od.SaveChanges();

                    var resultObs = new ObsModel(personId, OpenMRSConcepts.Obs_Lab_ALT, resultEnt.encounter_id, entryDt, location_id, visitId);
                    resultObs.value_numeric = org_Visit.ALT.Value;
                    resultObs.value_text = org_Visit.ALT.Value.ToString("0.00");
                    resultObs.value_datetime = entryDt;
                    od.Obs.Add(resultObs);
                    od.SaveChanges();
                }

                if (org_Visit.AST.HasValue)
                {
                    var orderObs = new ObsModel(personId, OpenMRSConcepts.Obs_Lab_Order, labEnt.encounter_id, entryDt, location_id, visitId, OpenMRSConcepts.Obs_Lab_AST);
                    od.Obs.Add(orderObs);
                    od.SaveChanges();

                    var resultObs = new ObsModel(personId, OpenMRSConcepts.Obs_Lab_AST, resultEnt.encounter_id, entryDt, location_id, visitId);
                    resultObs.value_numeric = org_Visit.AST.Value;
                    resultObs.value_text = org_Visit.AST.Value.ToString("0.00");
                    resultObs.value_datetime = entryDt;
                    od.Obs.Add(resultObs);
                    od.SaveChanges();
                }

                if (org_Visit.CD4.HasValue)
                {
                    var orderObs = new ObsModel(personId, OpenMRSConcepts.Obs_Lab_Order, labEnt.encounter_id, entryDt, location_id, visitId, OpenMRSConcepts.Obs_Lab_CD4);
                    od.Obs.Add(orderObs);
                    od.SaveChanges();

                    var resultObs = new ObsModel(personId, OpenMRSConcepts.Obs_Lab_CD4, resultEnt.encounter_id, entryDt, location_id, visitId);
                    resultObs.value_numeric = org_Visit.CD4.Value;
                    resultObs.value_text = org_Visit.CD4.Value.ToString();
                    resultObs.value_datetime = org_Visit.CD4ResultDt.HasValue ? org_Visit.CD4ResultDt.Value : entryDt;
                    resultObs.actual_collection_datetime = org_Visit.CD4SampleCollectDt;
                    od.Obs.Add(resultObs);
                    od.SaveChanges();
                }

                if (org_Visit.Cr.HasValue)
                {
                    var orderObs = new ObsModel(personId, OpenMRSConcepts.Obs_Lab_Order, labEnt.encounter_id, entryDt, location_id, visitId, OpenMRSConcepts.Obs_Lab_CR);
                    od.Obs.Add(orderObs);
                    od.SaveChanges();

                    var resultObs = new ObsModel(personId, OpenMRSConcepts.Obs_Lab_CR, resultEnt.encounter_id, entryDt, location_id, visitId);
                    resultObs.value_numeric = org_Visit.Cr.Value;
                    resultObs.value_text = org_Visit.Cr.Value.ToString();
                    resultObs.value_datetime = entryDt;
                    od.Obs.Add(resultObs);
                    od.SaveChanges();
                }

                if (org_Visit.Hb.HasValue)
                {
                    var orderObs = new ObsModel(personId, OpenMRSConcepts.Obs_Lab_Order, labEnt.encounter_id, entryDt, location_id, visitId, OpenMRSConcepts.Obs_Lab_Hb);
                    od.Obs.Add(orderObs);
                    od.SaveChanges();

                    var resultObs = new ObsModel(personId, OpenMRSConcepts.Obs_Lab_Hb, resultEnt.encounter_id, entryDt, location_id, visitId);
                    resultObs.value_text = org_Visit.Hb.Value.ToString();
                    resultObs.value_datetime = entryDt;
                    od.Obs.Add(resultObs);
                    od.SaveChanges();
                }

                if (org_Visit.VL.HasValue)
                {
                    var orderObs = new ObsModel(personId, OpenMRSConcepts.Obs_Lab_Order, labEnt.encounter_id, entryDt, location_id, visitId, OpenMRSConcepts.Obs_Lab_VL);
                    od.Obs.Add(orderObs);
                    od.SaveChanges();

                    var resultObs = new ObsModel(personId, OpenMRSConcepts.Obs_Lab_VL, resultEnt.encounter_id, entryDt, location_id, visitId);
                    resultObs.value_numeric = org_Visit.VL.Value;
                    resultObs.value_text = $"{(org_Visit.VL.Value < 50 ? true : false).ToString().ToLower()}|{org_Visit.VL.Value.ToString()}";
                    resultObs.value_datetime = org_Visit.VLResultDt.HasValue ? org_Visit.VLResultDt.Value : entryDt;
                    resultObs.actual_collection_datetime = org_Visit.VLSampleCollectDt;
                    od.Obs.Add(resultObs);
                    od.SaveChanges();
                }

                if (org_Visit.HBV.HasValue)
                {
                    var orderObs = new ObsModel(personId, OpenMRSConcepts.Obs_Lab_Order, labEnt.encounter_id, entryDt, location_id, visitId, OpenMRSConcepts.Obs_Lab_HBV);
                    od.Obs.Add(orderObs);
                    od.SaveChanges();

                    var resultObs = new ObsModel(personId, OpenMRSConcepts.Obs_Lab_HBV, resultEnt.encounter_id, entryDt, location_id, visitId);
                    resultObs.value_coded = org_Visit.HBV.Value ? OpenMRSConcepts.Obs_Lab_REACTIVE : OpenMRSConcepts.Obs_Lab_NON_REACTIVE;
                    resultObs.value_datetime = org_Visit.HBVResultDt.HasValue ? org_Visit.HBVResultDt.Value : entryDt;
                    resultObs.actual_collection_datetime = org_Visit.HBVSampleDt;
                    od.Obs.Add(resultObs);
                    od.SaveChanges();
                }

                if (org_Visit.HCV.HasValue)
                {
                    var orderObs = new ObsModel(personId, OpenMRSConcepts.Obs_Lab_Order, labEnt.encounter_id, entryDt, location_id, visitId, OpenMRSConcepts.Obs_Lab_HCV);
                    od.Obs.Add(orderObs);
                    od.SaveChanges();

                    var resultObs = new ObsModel(personId, OpenMRSConcepts.Obs_Lab_HCV, resultEnt.encounter_id, entryDt, location_id, visitId);
                    resultObs.value_coded = org_Visit.HCV.Value ? OpenMRSConcepts.Obs_Lab_REACTIVE : OpenMRSConcepts.Obs_Lab_NON_REACTIVE;
                    resultObs.value_datetime = org_Visit.HCVResultDt.HasValue ? org_Visit.HCVResultDt.Value : entryDt;
                    resultObs.actual_collection_datetime = org_Visit.HCVSampleDt;
                    od.Obs.Add(resultObs);
                    od.SaveChanges();
                }

                if (org_Visit.Gene_Xpert != null && org_Visit.Gene_Xpert != string.Empty)
                {
                    var orderObs = new ObsModel(personId, OpenMRSConcepts.Obs_Lab_Order, labEnt.encounter_id, entryDt, location_id, visitId, OpenMRSConcepts.Obs_Lab_GENEXPERT);
                    od.Obs.Add(orderObs);
                    od.SaveChanges();

                    var resultObs = new ObsModel(personId, OpenMRSConcepts.Obs_Lab_GENEXPERT, resultEnt.encounter_id, entryDt, location_id, visitId);
                    try
                    {
                        resultObs.value_coded = Int32.Parse(org_Visit.Gene_Xpert);
                        resultObs.value_datetime = entryDt;
                        resultObs.actual_collection_datetime = entryDt;
                        od.Obs.Add(resultObs);
                        od.SaveChanges();
                    }
                    catch { }                    
                }
                if (org_Visit.RBS.HasValue)
                {
                    var orderObs = new ObsModel(personId, OpenMRSConcepts.Obs_Lab_Order, labEnt.encounter_id, entryDt, location_id, visitId, OpenMRSConcepts.Obs_Lab_RBS);
                    od.Obs.Add(orderObs);
                    od.SaveChanges();

                    var resultObs = new ObsModel(personId, OpenMRSConcepts.Obs_Lab_RBS, resultEnt.encounter_id, entryDt, location_id, visitId);
                    resultObs.value_text = org_Visit.RBS.Value.ToString();
                    resultObs.value_datetime = entryDt;
                    od.Obs.Add(resultObs);
                    od.SaveChanges();
                }
                //  Suptum, CXR,, Platelet,


            }
        }
        private void FillOtherMedications(OpenMRSContext od, int personId, int visitId, int location_id, Models.Local.VisitModel org_Visit, DateTime entryDt, Models.Local.VisitModel prev_Visit)
        {
            if (org_Visit.IPT || org_Visit.CPT)
            {
                var medEnt = new EncounterModel(personId, OpenMRSCodes.ET_Consultation, entryDt, location_id, visitId, OpenMRSCodes.FORM_Other_Medications);
                od.Encounters.Add(medEnt);
                od.SaveChanges();
                var medEntPro = new EncounterProviderModel(medEnt.encounter_id);
                od.EncounterProviders.Add(medEntPro);
                od.SaveChanges();

                if (org_Visit.IPT && org_Visit.TptType==1)
                {
                    var obsGroup = new ObsModel(personId, OpenMRSConcepts.Obs_Prophylaxis_Group, medEnt.encounter_id, entryDt, location_id, visitId);
                    obsGroup.comments = "1";
                    od.Obs.Add(obsGroup);
                    od.SaveChanges();

                    var obsDrug = new ObsModel(personId, OpenMRSConcepts.Obs_Prophylaxis_Drug, medEnt.encounter_id, entryDt, location_id, visitId, OpenMRSCodes.Drug_IPT);
                    obsDrug.obs_group_id = obsGroup.obs_id;
                    od.Obs.Add(obsDrug);
                    od.SaveChanges();

                    var obsDuration = new ObsModel(personId, OpenMRSConcepts.Obs_Medication_Duration, medEnt.encounter_id, entryDt, location_id, visitId);
                    obsDuration.obs_group_id = obsGroup.obs_id;
                    int duration = 0;
                    if ((org_Visit.IPTStartDt.HasValue && prev_Visit != null && prev_Visit.IPT == false) || // first IPT
                        (org_Visit.IPTStartDt.HasValue && prev_Visit == null)) // first visit
                        duration = 180;
                    obsDuration.value_numeric = duration;
                    od.Obs.Add(obsDuration);
                    od.SaveChanges();

                    var obsDose = new ObsModel(personId, OpenMRSConcepts.Obs_Medication_Dosage, medEnt.encounter_id, entryDt, location_id, visitId);
                    obsDose.obs_group_id = obsGroup.obs_id;
                    obsDose.value_numeric = 300;    // INH 300 mg
                    od.Obs.Add(obsDose);
                    od.SaveChanges();

                    var obsQty = new ObsModel(personId, OpenMRSConcepts.Obs_Medication_QtyPerDose, medEnt.encounter_id, entryDt, location_id, visitId);
                    obsQty.obs_group_id = obsGroup.obs_id;
                    obsQty.value_numeric = 1;
                    obsQty.value_text = "1.0";
                    obsQty.value_complex = "1.0";
                    od.Obs.Add(obsQty);
                    od.SaveChanges();

                    var obsRoute = new ObsModel(personId, OpenMRSConcepts.Obs_Route_Administration, medEnt.encounter_id, entryDt, location_id, visitId);
                    obsRoute.obs_group_id = obsGroup.obs_id;
                    obsRoute.value_coded = OpenMRSCodes.Route_Oral;
                    od.Obs.Add(obsRoute);
                    od.SaveChanges();

                    var obsUnit = new ObsModel(personId, OpenMRSConcepts.Obs_Dose_Unit, medEnt.encounter_id, entryDt, location_id, visitId);
                    obsUnit.obs_group_id = obsGroup.obs_id;
                    obsUnit.value_coded = OpenMRSCodes.Dose_mg;
                    od.Obs.Add(obsUnit);
                    od.SaveChanges();

                    var obsFreq = new ObsModel(personId, OpenMRSConcepts.Obs_Medication_Frequency, medEnt.encounter_id, entryDt, location_id, visitId);
                    obsFreq.obs_group_id = obsGroup.obs_id;
                    obsFreq.value_coded = OpenMRSCodes.Frequency_OD;
                    od.Obs.Add(obsFreq);
                    od.SaveChanges();

                    var dop = new DrugObsProcessedModel(obsGroup.obs_id, personId, entryDt, (decimal)duration);
                    od.DrugObsProcess.Add(dop);
                    od.SaveChanges();                    
                }

                if (org_Visit.CPT)
                {
                    var obsGroup = new ObsModel(personId, OpenMRSConcepts.Obs_Prophylaxis_Group, medEnt.encounter_id, entryDt, location_id, visitId);
                    obsGroup.comments = "1";
                    od.Obs.Add(obsGroup);
                    od.SaveChanges();

                    var obsDrug = new ObsModel(personId, OpenMRSConcepts.Obs_Prophylaxis_Drug, medEnt.encounter_id, entryDt, location_id, visitId, OpenMRSCodes.Drug_CPT);
                    obsDrug.obs_group_id = obsGroup.obs_id;
                    od.Obs.Add(obsDrug);
                    od.SaveChanges();

                    var obsDuration = new ObsModel(personId, OpenMRSConcepts.Obs_Medication_Duration, medEnt.encounter_id, entryDt, location_id, visitId);
                    obsDuration.obs_group_id = obsGroup.obs_id;
                    int duration = (org_Visit.NextVisitDt - org_Visit.VisitDt).Days;
                    obsDuration.value_numeric = duration;
                    od.Obs.Add(obsDuration);
                    od.SaveChanges();

                    var obsDose = new ObsModel(personId, OpenMRSConcepts.Obs_Medication_Dosage, medEnt.encounter_id, entryDt, location_id, visitId);
                    obsDose.obs_group_id = obsGroup.obs_id;
                    obsDose.value_numeric = 960;    // CPT 960 mg
                    od.Obs.Add(obsDose);
                    od.SaveChanges();

                    var obsQty = new ObsModel(personId, OpenMRSConcepts.Obs_Medication_QtyPerDose, medEnt.encounter_id, entryDt, location_id, visitId);
                    obsQty.obs_group_id = obsGroup.obs_id;
                    obsQty.value_numeric = 1;
                    obsQty.value_text = "1.0";
                    obsQty.value_complex = "1.0";
                    od.Obs.Add(obsQty);
                    od.SaveChanges();

                    var obsRoute = new ObsModel(personId, OpenMRSConcepts.Obs_Route_Administration, medEnt.encounter_id, entryDt, location_id, visitId);
                    obsRoute.obs_group_id = obsGroup.obs_id;
                    obsRoute.value_coded = OpenMRSCodes.Route_Oral;
                    od.Obs.Add(obsRoute);
                    od.SaveChanges();

                    var obsUnit = new ObsModel(personId, OpenMRSConcepts.Obs_Dose_Unit, medEnt.encounter_id, entryDt, location_id, visitId);
                    obsUnit.obs_group_id = obsGroup.obs_id;
                    obsUnit.value_coded = OpenMRSCodes.Dose_mg;
                    od.Obs.Add(obsUnit);
                    od.SaveChanges();

                    var obsFreq = new ObsModel(personId, OpenMRSConcepts.Obs_Medication_Frequency, medEnt.encounter_id, entryDt, location_id, visitId);
                    obsFreq.obs_group_id = obsGroup.obs_id;
                    obsFreq.value_coded = OpenMRSCodes.Frequency_OD;
                    od.Obs.Add(obsFreq);
                    od.SaveChanges();

                    var dop = new DrugObsProcessedModel(obsGroup.obs_id, personId, entryDt, (decimal)duration);
                    od.DrugObsProcess.Add(dop);
                    od.SaveChanges();
                }
            }
        }
        private void FillARTDrug(OpenMRSContext od, int personId, int visitId, int location_id, Models.Local.VisitModel org_Visit, DateTime entryDt, int totalDays, out bool onART, out bool isStart)
        {
            onART = false;
            isStart = false;
            int prevDrugOrderId = 0;
            int prevDrugOrderId2 = 0;
            int prevDrugEntId = 0;
            int prevDrugEntId2 = 0;
            int CurrentArtProgramId = 0;

            var ArtPrograms = od.PatientPrograms.Where(x => x.voided == false && x.patient_id == personId && x.program_id == OpenMRSCodes.PROGRAM_ART
            && x.date_completed == null).OrderByDescending(x => x.date_enrolled).ToList();
            if (ArtPrograms.Count > 0)
            {
                onART = true;
                CurrentArtProgramId = ArtPrograms[0].patient_program_id;
                var Orders = od.Orders.Where(x => x.voided == false && x.patient_id == personId && x.discontinued_date == null).OrderByDescending(x => x.start_date).ToList();
                if (Orders.Count > 0)
                {
                    prevDrugOrderId = Orders[0].order_id;
                    prevDrugEntId = Orders[0].encounter_id.Value;
                    if (Orders.Count > 1)
                    {
                        prevDrugOrderId2 = Orders[1].order_id;
                        prevDrugEntId2 = Orders[1].encounter_id.Value;
                    }                        
                }
                else
                    return;
            }
            // ART Drug
            #region First Time ART
            // Pre-ART
            if (org_Visit.ArtChangeType == GlobalVars.ART_PRE)
            {

            }
            // Initiate
            else if ((org_Visit.ArtChangeType == GlobalVars.ART_Tx && !onART) ||
            (org_Visit.ArtChangeType == GlobalVars.ART_RESTART || org_Visit.ArtChangeType == GlobalVars.ART_RESTART_SUB || org_Visit.ArtChangeType == GlobalVars.ART_RESTART_SWITCH))
            {
                // Enroll ART Program
                var artProgram = new PatientProgramModel(personId, OpenMRSCodes.PROGRAM_ART, entryDt, location_id, visitId);
                od.PatientPrograms.Add(artProgram);
                od.SaveChanges();
                CurrentArtProgramId = artProgram.patient_program_id;

                var initEnt = new EncounterModel(personId, OpenMRSCodes.ET_ART, entryDt, location_id, visitId, OpenMRSCodes.FORM_ART);
                od.Encounters.Add(initEnt);
                od.SaveChanges();
                var initEntPro = new EncounterProviderModel(initEnt.encounter_id);
                od.EncounterProviders.Add(initEntPro);
                od.SaveChanges();

                // Give ART
                var orderEnt = new EncounterModel(personId, OpenMRSCodes.ET_Regimen_Order, entryDt, location_id, visitId);
                od.Encounters.Add(orderEnt);
                od.SaveChanges();
                var orderEntPro = new EncounterProviderModel(orderEnt.encounter_id);
                od.EncounterProviders.Add(orderEntPro);
                od.SaveChanges();

                prevDrugEntId = orderEnt.encounter_id;

                var regimenOrder = new OrderModel(personId, OpenMRSCodes.OT_Drug_Order, orderEnt.encounter_id, entryDt);
                regimenOrder.concept_id = ARTRegimenHelper.ArtConceptDict[org_Visit.ArtDrugName1];
                od.Orders.Add(regimenOrder);
                od.SaveChanges();

                var drugOrder = new DrugOrderModel(regimenOrder.order_id, "tab", "od");
                od.DrugOrders.Add(drugOrder);
                od.SaveChanges();
                prevDrugOrderId = drugOrder.order_id;

                var drugFullName = org_Visit.ArtDrugCombined;
                var drugFullDosage = org_Visit.ArtDosageCombined;

                // If there is second drug
                if (org_Visit.ArtDrugName2 != null && org_Visit.ArtDrugName2.Length > 0)
                {
                    var regimenOrder2 = new OrderModel(personId, OpenMRSCodes.OT_Drug_Order, prevDrugEntId, entryDt);
                    regimenOrder2.concept_id = ARTRegimenHelper.ArtConceptDict[org_Visit.ArtDrugName2];
                    od.Orders.Add(regimenOrder2);
                    od.SaveChanges();
                    prevDrugOrderId2 = regimenOrder2.order_id;

                    var drugOrder2 = new DrugOrderModel(prevDrugOrderId2, "tab", "od");
                    od.DrugOrders.Add(drugOrder2);
                    od.SaveChanges();
                }

                // Give every time for Legacy Data
                var doProcess = new DrugOrderProcessedModel(personId, prevDrugOrderId, org_Visit.ArtDrugDose1 + " mg", DoseWithUnit(drugFullDosage),
                    1, OpenMRSCodes.DO_Oral, totalDays, drugFullName,
                    "Start", GlobalVars.FirstLineART, entryDt, entryDt, true, totalDays, visitId);

                if (org_Visit.ArtLine == 2)
                    doProcess.type_of_regimen = GlobalVars.SecondLineART;

                if (org_Visit.ArtChangeType == GlobalVars.ART_RESTART)
                    doProcess.regimen_change_type = "Restart_Continue";
                else if (org_Visit.ArtChangeType == GlobalVars.ART_RESTART_SUB)
                    doProcess.regimen_change_type = "Restart_Substitute";
                else if (org_Visit.ArtChangeType == GlobalVars.ART_RESTART_SWITCH)
                    doProcess.regimen_change_type = "Restart_Switch";
                od.DrugOrderProcess.Add(doProcess);
                od.SaveChanges();

                // If there is second drug
                if (org_Visit.ArtDrugName2 != null && org_Visit.ArtDrugName2.Length > 0)
                {
                    var doProcess2 = new DrugOrderProcessedModel(personId, prevDrugOrderId2, org_Visit.ArtDrugDose2 + " mg", DoseWithUnit(drugFullDosage),
                    1, OpenMRSCodes.DO_Oral, totalDays, drugFullName,
                    "Start", GlobalVars.FirstLineART, entryDt, entryDt, true, totalDays, visitId);

                    if (org_Visit.ArtLine == 2)
                        doProcess2.type_of_regimen = GlobalVars.SecondLineART;
                    
                    if (org_Visit.ArtChangeType == GlobalVars.ART_RESTART)
                        doProcess.regimen_change_type = "Restart_Continue";
                    else if (org_Visit.ArtChangeType == GlobalVars.ART_RESTART_SUB)
                        doProcess.regimen_change_type = "Restart_Substitute";
                    else if (org_Visit.ArtChangeType == GlobalVars.ART_RESTART_SWITCH)
                        doProcess.regimen_change_type = "Restart_Switch";

                    od.DrugOrderProcess.Add(doProcess2);
                    od.SaveChanges();
                }

                onART = true;
                isStart = true;
            }
            // Continue
            else if (org_Visit.ArtChangeType == GlobalVars.ART_Tx && onART)
            {
                var drugFullName = org_Visit.ArtDrugCombined;
                var drugFullDosage = org_Visit.ArtDosageCombined;
                if (prevDrugOrderId2 > 0)
                {
                    drugFullName += "+" + org_Visit.ArtDrugName2;
                    drugFullDosage += "+" + org_Visit.ArtDrugDose2;
                }

                var doProcess = new DrugOrderProcessedModel(personId, prevDrugOrderId, org_Visit.ArtDrugDose1 + " mg", DoseWithUnit(drugFullDosage),
                    1, OpenMRSCodes.DO_Oral, totalDays, drugFullName,
                    "Continue", "First line Anti-retoviral drugs", entryDt, entryDt, true, totalDays, visitId);
                if (org_Visit.ArtLine > 0)
                    doProcess.type_of_regimen = GlobalVars.ArtLineDict[org_Visit.ArtLine];

                od.DrugOrderProcess.Add(doProcess);
                od.SaveChanges();

                if (prevDrugOrderId2 > 0)
                {
                    var doProcess2 = new DrugOrderProcessedModel(personId, prevDrugOrderId2, org_Visit.ArtDrugDose2 + " mg", DoseWithUnit(drugFullDosage),
                        1, OpenMRSCodes.DO_Oral, totalDays, drugFullName,
                    "Continue", "First line Anti-retoviral drugs", entryDt, entryDt, true, totalDays, visitId);
                    if (org_Visit.ArtLine > 0)
                        doProcess.type_of_regimen = GlobalVars.ArtLineDict[org_Visit.ArtLine];

                    od.DrugOrderProcess.Add(doProcess2);
                    od.SaveChanges();
                }
                isStart = false;
            }
            else if (org_Visit.ArtChangeType == GlobalVars.ART_SUB || org_Visit.ArtChangeType == GlobalVars.ART_SWITCH || org_Visit.ArtChangeType == GlobalVars.ART_STOP)
            {

                int artReason = org_Visit.ArtReason;
                if (org_Visit.ArtChangeType == GlobalVars.ART_SUB && !GlobalVars.ArtSubConceptDict.ContainsKey(artReason))
                    artReason = 6; // Others
                else if (org_Visit.ArtChangeType == GlobalVars.ART_SWITCH && !GlobalVars.ArtSwitchConceptDict.ContainsKey(artReason))
                    artReason = 1;
                else if (org_Visit.ArtChangeType == GlobalVars.ART_STOP && !GlobalVars.ArtStopConceptDict.ContainsKey(artReason))
                    artReason = 9;

                // discontinue all previous orders
                if (prevDrugOrderId > 0)
                {
                    var prevOrder = od.Orders.FirstOrDefault(x => x.order_id == prevDrugOrderId);
                    prevOrder.discontinued = true;
                    prevOrder.discontinued_date = entryDt;
                    prevOrder.discontinued_by = GlobalVars.UserID;
                    if (org_Visit.ArtChangeType == GlobalVars.ART_STOP)
                        prevOrder.discontinued_reason = GlobalVars.ArtStopConceptDict[artReason];
                    else if (org_Visit.ArtChangeType == GlobalVars.ART_SWITCH)
                        prevOrder.discontinued_reason = GlobalVars.ArtSwitchConceptDict[artReason];
                    else
                        prevOrder.discontinued_reason = GlobalVars.ArtSubConceptDict[artReason];
                    od.Entry(prevOrder).State = EntityState.Modified;
                    od.SaveChanges();
                }

                // discontinue second drug
                if (prevDrugOrderId2 > 0)
                {
                    var prevOrder2 = od.Orders.Where(x => x.order_id == prevDrugOrderId2).FirstOrDefault();
                    prevOrder2.discontinued = true;
                    prevOrder2.discontinued_date = entryDt;
                    prevOrder2.discontinued_by = GlobalVars.UserID;
                    if (org_Visit.ArtChangeType == GlobalVars.ART_STOP)
                        prevOrder2.discontinued_reason = GlobalVars.ArtStopConceptDict[artReason];
                    else if (org_Visit.ArtChangeType == GlobalVars.ART_SWITCH)
                        prevOrder2.discontinued_reason = GlobalVars.ArtSwitchConceptDict[artReason];
                    else
                        prevOrder2.discontinued_reason = GlobalVars.ArtSubConceptDict[artReason];
                    od.Entry(prevOrder2).State = EntityState.Modified;
                    od.SaveChanges();
                }

                // discontinue drug order processed
                var prevDOPs = od.DrugOrderProcess.Where(x => x.drug_order == prevDrugOrderId).ToList();
                foreach (var prevDOP in prevDOPs)
                {
                    prevDOP.discontinued_date = entryDt;
                    od.Entry(prevDOP).State = EntityState.Modified;
                    od.SaveChanges();
                }


                // discontinue second drug order processed
                if (prevDrugOrderId2 > 0)
                {
                    var prevDOPs2 = od.DrugOrderProcess.Where(x => x.drug_order == prevDrugOrderId2).ToList();
                    foreach (var prevDOP2 in prevDOPs2)
                    {
                        prevDOP2.discontinued_date = entryDt;
                        od.Entry(prevDOP2).State = EntityState.Modified;
                        od.SaveChanges();
                    }
                }
                // reset
                prevDrugOrderId = 0;
                prevDrugOrderId2 = 0;
                isStart = false;
            }
            #endregion

            if (org_Visit.ArtChangeType == GlobalVars.ART_SUB || org_Visit.ArtChangeType == GlobalVars.ART_SWITCH)
            {
                // Give new ART
                var orderEnt = new EncounterModel(personId, OpenMRSCodes.ET_Regimen_Order, entryDt, location_id, visitId);
                od.Encounters.Add(orderEnt);
                od.SaveChanges();
                prevDrugEntId = orderEnt.encounter_id;

                var orderEntPro = new EncounterProviderModel(prevDrugEntId);
                od.EncounterProviders.Add(orderEntPro);
                od.SaveChanges();

                var regimenOrder = new OrderModel(personId, OpenMRSCodes.OT_Drug_Order, prevDrugEntId, entryDt);
                // Need to ART regimen concept ID
                regimenOrder.concept_id = ARTRegimenHelper.ArtConceptDict[org_Visit.ArtDrugName1];
                od.Orders.Add(regimenOrder);
                od.SaveChanges();

                var drugOrder = new DrugOrderModel(regimenOrder.order_id, "tab", "od");
                od.DrugOrders.Add(drugOrder);
                od.SaveChanges();
                prevDrugOrderId = drugOrder.order_id;

                var drugFullName = org_Visit.ArtDrugCombined;
                var drugFullDosage = org_Visit.ArtDosageCombined;

                // If there is second drug
                if (org_Visit.ArtDrugName2 != null && org_Visit.ArtDrugName2.Length > 0)
                {
                    var regimenOrder2 = new OrderModel(personId, OpenMRSCodes.OT_Drug_Order, prevDrugEntId, entryDt);
                    regimenOrder2.concept_id = ARTRegimenHelper.ArtConceptDict[org_Visit.ArtDrugName2];
                    od.Orders.Add(regimenOrder2);
                    od.SaveChanges();
                    prevDrugOrderId2 = regimenOrder2.order_id;

                    var drugOrder2 = new DrugOrderModel(prevDrugOrderId2, "tab", "od");
                    od.DrugOrders.Add(drugOrder2);
                    od.SaveChanges();

                    drugFullName += "+" + org_Visit.ArtDrugName2;
                    drugFullDosage += "+" + org_Visit.ArtDrugDose2;
                }

                // Give every time for Legacy Data
                var doProcess = new DrugOrderProcessedModel(personId, prevDrugOrderId, org_Visit.ArtDrugDose1 + " mg", DoseWithUnit(drugFullDosage),
                    1, OpenMRSCodes.DO_Oral, totalDays, drugFullName,
                    "Start", GlobalVars.FirstLineART, entryDt, entryDt, true, totalDays, visitId);

                if (org_Visit.ArtChangeType == GlobalVars.ART_SUB)
                    doProcess.regimen_change_type = "Substitute";
                else if (org_Visit.ArtChangeType == GlobalVars.ART_SWITCH)
                    doProcess.regimen_change_type = "Switch";

                if (org_Visit.ArtLine == 2)
                    doProcess.type_of_regimen = GlobalVars.SecondLineART;

                od.DrugOrderProcess.Add(doProcess);
                od.SaveChanges();

                // If there is second drug
                if (org_Visit.ArtDrugName2 != null && org_Visit.ArtDrugName2.Length > 0)
                {
                    var doProcess2 = new DrugOrderProcessedModel(personId, prevDrugOrderId2, org_Visit.ArtDrugDose2 + " mg", DoseWithUnit(drugFullDosage),
                    1, OpenMRSCodes.DO_Oral, totalDays, drugFullName,
                    "Start", GlobalVars.FirstLineART, entryDt, entryDt, true, totalDays, visitId);

                    if (org_Visit.ArtChangeType == GlobalVars.ART_SUB)
                        doProcess.regimen_change_type = "Substitute";
                    else if (org_Visit.ArtChangeType == GlobalVars.ART_SWITCH)
                        doProcess.regimen_change_type = "Switch";

                    if (org_Visit.ArtLine == 2)
                        doProcess.type_of_regimen = GlobalVars.SecondLineART;

                    od.DrugOrderProcess.Add(doProcess2);
                    od.SaveChanges();
                }
            }

            if (org_Visit.ArtChangeType == GlobalVars.ART_STOP && onART)
            {
                var currentProgram = od.PatientPrograms.Where(x => x.patient_program_id == CurrentArtProgramId).FirstOrDefault();
                if (currentProgram != null)
                {
                    currentProgram.date_completed = entryDt;
                    od.Entry(currentProgram).State = EntityState.Modified;
                }

                var stopEnt = new EncounterModel(personId, OpenMRSCodes.ET_Stop_ART, entryDt, location_id, visitId, OpenMRSCodes.FORM_Stop_ART);
                od.Encounters.Add(stopEnt);
                od.SaveChanges();
                var stopEntPro = new EncounterProviderModel(stopEnt.encounter_id);
                od.EncounterProviders.Add(stopEntPro);
                od.SaveChanges();

                var stopObs = new ObsModel(personId, OpenMRSConcepts.Obs_Stop_ART, stopEnt.encounter_id, entryDt, location_id, visitId);
                od.Obs.Add(stopObs);
                od.SaveChanges();

                onART = false;
            }
        }
        private void FillVisitDetail(OpenMRSContext od, int personId, int visitId, Models.Local.VisitModel org_visit, string site, bool isStart, bool onART, string enrollStr, OutcomeModel outcome, bool wasReEntry)
        {
            var vd = new VisitDetailModel(org_visit, site, personId, visitId, isStart, onART, enrollStr, outcome, wasReEntry);
            vd.visit_id = visitId;
            od.VisitDetails.Add(vd);
            od.SaveChanges();
        }

        // Combined dose with its unit once: newer visits already end in "mg" ("300+300+400 mg"), older ones don't.
        private static string DoseWithUnit(string dose)
        {
            if (string.IsNullOrEmpty(dose)) return " mg"; // same text as before for a missing dose
            return dose.TrimEnd().EndsWith("mg", StringComparison.OrdinalIgnoreCase) ? dose : dose + " mg";
        }

        private int GiveARTDrug(OpenMRSContext od, int personId, int PrevDrugEntId, DateTime entryDt, string ArtDrugName, string ArtDrugDose, string drugFullName, string drugFullDosage, int totalDays, int visitId, int artLine, int artChangeType, bool isArtHistory)
        {
            var regimenOrder = new OrderModel(personId, OpenMRSCodes.OT_Drug_Order, PrevDrugEntId, entryDt);
            Console.WriteLine($"ArtDrugName : {personId} :> {ArtDrugName}");
            regimenOrder.concept_id = ARTRegimenHelper.ArtConceptDict[ArtDrugName.Trim()];
            od.Orders.Add(regimenOrder);
            od.SaveChanges();
            int orderId = regimenOrder.order_id;

            var drugOrder = new DrugOrderModel(orderId, "tab", "od");
            od.DrugOrders.Add(drugOrder);
            od.SaveChanges();

            // Give every time for Legacy Data
            var doProcess = new DrugOrderProcessedModel(personId, orderId, ArtDrugDose + " mg", DoseWithUnit(drugFullDosage),
                1, OpenMRSCodes.DO_Oral, totalDays, drugFullName,
                "Start", GlobalVars.FirstLineART, entryDt, entryDt, true, totalDays, visitId);

            if (artLine == 2)
                doProcess.type_of_regimen = GlobalVars.SecondLineART;
            else if (artLine == 3)
                doProcess.type_of_regimen = GlobalVars.ThirdLineART;

            if (isArtHistory)
                doProcess.regimen_change_type = "Continue";
            else if (artChangeType == GlobalVars.ART_SUB)
                doProcess.regimen_change_type = "Substitute";
            else if (artChangeType == GlobalVars.ART_SWITCH)
                doProcess.regimen_change_type = "Switch";
            else if (artChangeType == GlobalVars.ART_RESTART)
                doProcess.regimen_change_type = "Restart_Continue";
            else if (artChangeType == GlobalVars.ART_RESTART_SUB)
                doProcess.regimen_change_type = "Restart_Substitute";
            else if (artChangeType == GlobalVars.ART_RESTART_SWITCH)
                doProcess.regimen_change_type = "Restart_Switch";
            od.DrugOrderProcess.Add(doProcess);
            od.SaveChanges();

            return orderId;
        }
        private void DiscontinueARTDrug(OpenMRSContext od, int orderId, DateTime entryDt, int artChangeType, int artReason)
        {
            var prevOrder = od.Orders.FirstOrDefault(x => x.order_id == orderId);
            prevOrder.discontinued = true;
            prevOrder.discontinued_date = entryDt;
            prevOrder.discontinued_by = GlobalVars.UserID;
            if (artChangeType == GlobalVars.ART_STOP)
                prevOrder.discontinued_reason = GlobalVars.ArtStopConceptDict[artReason];
            else if (artChangeType == GlobalVars.ART_SWITCH)
                prevOrder.discontinued_reason = GlobalVars.ArtSwitchConceptDict[artReason];
            else
                prevOrder.discontinued_reason = GlobalVars.ArtSubConceptDict[artReason];
            od.Entry(prevOrder).State = EntityState.Modified;
            od.SaveChanges();

            // discontinue drug order processed
            var prevDOPs = od.DrugOrderProcess.Where(x => x.drug_order == orderId).ToList();
            foreach (var prevDOP in prevDOPs)
            {
                prevDOP.discontinued_date = entryDt;
                od.Entry(prevDOP).State = EntityState.Modified;
                od.SaveChanges();
            }
        }
        public string RandomString(int length)
        {
            var random = new Random();
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            return new string(Enumerable.Repeat(chars, length)
              .Select(s => s[random.Next(s.Length)]).ToArray());
        }
        private string generateOpenMRSId(int personId)
        {
            string baseline = "M";
            int n = 25;
            List<int> points = new List<int>();

            Dictionary<int, string> ReadyOpenMRSIds = new Dictionary<int, string>();
            points.Clear();

            int baseP = personId;
            int lastPoint = baseP % n;
            baseP /= n;

            while (baseP > 0)
            {
                points.Insert(0, baseP % n);  // remainder always 0–24
                baseP /= n;
            }

            StringBuilder sb = new StringBuilder();
            sb.Append(baseline);
            foreach (var point in points)
            {
                sb.Append(LuhnString[point]);
            }
            sb.Append(LuhnString[lastPoint]);
            var input = sb.ToString();

            int factor = 2;
            int sum = 10000;

            for (int i = input.Length - 1; i >= 0; i--)
            {
                int codePoint = LuhnString.IndexOf(input[i]);
                int addend = factor * codePoint;
                factor = (factor == 2) ? 1 : 2;
                addend = ((int)addend / n) + (addend % n);
                sum += addend;
            }

            int remainder = sum % n;
            int checkCharacterIndex = (n - remainder) % n;

            sb.Append(LuhnString[checkCharacterIndex]);
            return sb.ToString();
        }
        /// <summary>
        /// Migrates one patient's HepC record. Call once in the first-visit block,
        /// right after the Lab History region.
        /// </summary>
        private void FillHepCForm(OpenMRSContext od, int personId, int? visitId, int location_id, HepCModel hepc, DateTime hepcDt, string hcv_id)
        {
            var hepcProgram = new PatientProgramModel(personId, OpenMRSCodes.PROGRAM_HCV, hepcDt, location_id, visitId);
            od.PatientPrograms.Add(hepcProgram);
            od.SaveChanges();

            #region Identifier
            if (!string.IsNullOrWhiteSpace(hcv_id))
            {
                var hepcId = new PatientIdentifierModel();
                hepcId.patient_id = personId;
                hepcId.identifier_type = OpenMRSCodes.PIT_HCV_Number;
                hepcId.identifier = hcv_id.Trim();
                hepcId.location_id = location_id;
                od.PatientIdentifiers.Add(hepcId);
                od.SaveChanges();
            }
            #endregion

            #region Encounter
            var ent = new EncounterModel(personId, OpenMRSCodes.ET_HIV_Enrollment, hepcDt, location_id, visitId, OpenMRSCodes.FORM_Hep_C_Tx);
            od.Encounters.Add(ent);
            od.SaveChanges();
            var entPro = new EncounterProviderModel(ent.encounter_id);
            od.EncounterProviders.Add(entPro);
            od.SaveChanges();
            var encId = ent.encounter_id;
            #endregion

            #region HepC Type (Co/Mono)
            if(hepc.MonoHepC)
                HepCCoded(od, personId, OpenMRSConcepts.Obs_HepC_Enroll_Type, OpenMRSConcepts.Obs_HepC_Enroll_Mono, encId, hepcDt, location_id, visitId);
            else if(hepc.CoHepC)
                HepCCoded(od, personId, OpenMRSConcepts.Obs_HepC_Enroll_Type, OpenMRSConcepts.Obs_HepC_Enroll_Co, encId, hepcDt, location_id, visitId);
            #endregion

            #region Mode of transmission / risk factor (multi-select, ungrouped)
            int q = OpenMRSConcepts.Obs_HepC_RiskFactor;
            HepCSelect(od, personId, q, hepc.BloodTransfusion, OpenMRSConcepts.OV_HepC_RF_BloodTransfusion, encId, hepcDt, location_id, visitId);
            HepCSelect(od, personId, q, hepc.Renaldialysis, OpenMRSConcepts.OV_HepC_RF_RenalDialysis, encId, hepcDt, location_id, visitId);
            HepCSelect(od, personId, q, hepc.Sugery, OpenMRSConcepts.OV_HepC_RF_Surgery, encId, hepcDt, location_id, visitId);
            HepCSelect(od, personId, q, hepc.Dentalreatment, OpenMRSConcepts.OV_HepC_RF_DentalTreatment, encId, hepcDt, location_id, visitId);
            HepCSelect(od, personId, q, hepc.Tatooing, OpenMRSConcepts.OV_HepC_RF_Tattooing, encId, hepcDt, location_id, visitId);
            HepCSelect(od, personId, q, hepc.PeoplewhoInjectDrugs, OpenMRSConcepts.OV_HepC_RF_IDU, encId, hepcDt, location_id, visitId);
            HepCSelect(od, personId, q, hepc.UnsafeSex, OpenMRSConcepts.OV_HepC_RF_UnsafeSex, encId, hepcDt, location_id, visitId);
            HepCSelect(od, personId, q, hepc.FamilyInfection, OpenMRSConcepts.OV_HepC_RF_FamilyInfection, encId, hepcDt, location_id, visitId);
            HepCSelect(od, personId, q, hepc.Unknown, OpenMRSConcepts.OV_HepC_RF_Unknown, encId, hepcDt, location_id, visitId);
            #endregion

            #region Key population (multi-select, ungrouped)
            q = OpenMRSConcepts.Obs_HepC_KeyPopulation;
            HepCSelect(od, personId, q, hepc.HepC_Msm, OpenMRSConcepts.OV_HepC_KP_MSM, encId, hepcDt, location_id, visitId);
            HepCSelect(od, personId, q, hepc.SexWorker, OpenMRSConcepts.OV_HepC_KP_SW, encId, hepcDt, location_id, visitId);
            HepCSelect(od, personId, q, hepc.HealthCareWorker, OpenMRSConcepts.OV_HepC_KP_HCW, encId, hepcDt, location_id, visitId);
            HepCSelect(od, personId, q, hepc.HepCPeoplinjectdrugs, OpenMRSConcepts.OV_HepC_KP_PWID, encId, hepcDt, location_id, visitId);
            HepCSelect(od, personId, q, hepc.PLHIV, OpenMRSConcepts.OV_HepC_KP_PLHIV, encId, hepcDt, location_id, visitId);
            #endregion

            #region Comorbidities (multi-select, ungrouped + Other text)
            q = OpenMRSConcepts.Obs_HepC_Comorbidity;
            HepCSelect(od, personId, q, hepc.Nil, OpenMRSConcepts.OV_HepC_Como_Nil, encId, hepcDt, location_id, visitId);
            HepCSelect(od, personId, q, hepc.DiabetesMellitus, OpenMRSConcepts.OV_HepC_Como_Diabetes, encId, hepcDt, location_id, visitId);
            HepCSelect(od, personId, q, hepc.HepC_Alcoholism, OpenMRSConcepts.OV_HepC_Como_Alcoholism, encId, hepcDt, location_id, visitId);
            HepCSelect(od, personId, q, hepc.MentalHealthDisorders, OpenMRSConcepts.OV_HepC_Como_MentalHealth, encId, hepcDt, location_id, visitId);
            HepCSelect(od, personId, q, hepc.nash, OpenMRSConcepts.OV_HepC_Como_NASH, encId, hepcDt, location_id, visitId);
            HepCSelect(od, personId, q, hepc.Cancer, OpenMRSConcepts.OV_HepC_Como_Cancer, encId, hepcDt, location_id, visitId);
            HepCSelect(od, personId, q, hepc.AutoimmuneDisorders, OpenMRSConcepts.OV_HepC_Como_Autoimmune, encId, hepcDt, location_id, visitId);
            HepCSelect(od, personId, q, hepc.Hypertension, OpenMRSConcepts.OV_HepC_Como_Hypertension, encId, hepcDt, location_id, visitId);
            HepCSelect(od, personId, q, hepc.ChronicKidneyDisease, OpenMRSConcepts.OV_HepC_Como_CKD, encId, hepcDt, location_id, visitId);
            if (hepc.HepC_Como_Other)
            {
                HepCSelect(od, personId, q, true, OpenMRSConcepts.OV_HepC_Como_Other, encId, hepcDt, location_id, visitId);
                HepCText(od, personId, OpenMRSConcepts.Obs_HepC_Comorbidity_Other, hepc.Como_Other, encId, hepcDt, location_id, visitId);
            }
            #endregion

            #region HCV / HBV serology (each test = obs group)
            AddSerology(od, personId, encId, hepcDt, location_id,
                OpenMRSConcepts.Obs_HepC_AntiHcv_Group, OpenMRSConcepts.Obs_HepC_AntiHcv_Result,
                CodedOrNull(OpenMRSConcepts.HepCAntiHcvConceptDict, hepc.AntiHcvResult),
                null, hepc.AntiHcvTestDate, hepc.AntiHcvResultDate, hepc.AntiHcvRemark, visitId);

            AddSerology(od, personId, encId, hepcDt, location_id,
                OpenMRSConcepts.Obs_HepC_HcvRna_Group, OpenMRSConcepts.Obs_HepC_HcvRna_Result,
                CodedOrNull(OpenMRSConcepts.HepCHcvRnaConceptDict, hepc.HcvRnaResult),
                null, hepc.HcvRnaTestDate, hepc.HcvRnaResultDate, hepc.HcvRnaRemark, visitId);

            // genotyping result is free text
            AddSerology(od, personId, encId, hepcDt, location_id,
                OpenMRSConcepts.Obs_HepC_Genotype_Group, OpenMRSConcepts.Obs_HepC_Genotype_Result,
                null, hepc.HcvResult, hepc.HcvTestDate, hepc.HcvResultDate, hepc.HcvRemark, visitId);

            AddSerology(od, personId, encId, hepcDt, location_id,
                OpenMRSConcepts.Obs_HepC_HbsAg_Group, OpenMRSConcepts.Obs_HepC_HbsAg_Result,
                CodedOrNull(OpenMRSConcepts.HepCHbsAgConceptDict, hepc.HbsAgResult),
                null, hepc.HbsAgTestDate, hepc.HbsAgResultDate, hepc.HbsAgRemark, visitId);

            // HBV vaccination status (radio group, ungrouped)
            if (hepc.Bvaccination_Comp)
                HepCCoded(od, personId, OpenMRSConcepts.Obs_HepC_HBV_Vaccination, OpenMRSConcepts.OV_HepC_Vacc_Completed, encId, hepcDt, location_id, visitId);
            else if (hepc.Bvaccination_ImComp)
                HepCCoded(od, personId, OpenMRSConcepts.Obs_HepC_HBV_Vaccination, OpenMRSConcepts.OV_HepC_Vacc_Incomplete, encId, hepcDt, location_id, visitId);
            else if (hepc.Bvaccination_Never)
                HepCCoded(od, personId, OpenMRSConcepts.Obs_HepC_HBV_Vaccination, OpenMRSConcepts.OV_HepC_Vacc_Never, encId, hepcDt, location_id, visitId);
            #endregion

            #region Treatment assessment (ungrouped; AST & Platelets not migrated)
            HepCText(od, personId, OpenMRSConcepts.Obs_HepC_ApriScore, hepc.ApriScore, encId, hepcDt, location_id, visitId);
            HepCNumeric(od, personId, OpenMRSConcepts.Obs_HepC_Platelet, ParseDecimal(hepc.Platelets), encId, hepcDt, location_id, visitId);
            HepCNumeric(od, personId, OpenMRSConcepts.Obs_HepC_AST, ParseDecimal(hepc.AST), encId, hepcDt, location_id, visitId);
            HepCCodedIf(od, personId, OpenMRSConcepts.Obs_HepC_CirrhosisStatus, OpenMRSConcepts.HepCCirrConceptDict, hepc.CirrStatus, encId, hepcDt, location_id, visitId);
            HepCCodedIf(od, personId, OpenMRSConcepts.Obs_HepC_HepatocellularStatus, OpenMRSConcepts.HepCHepaConceptDict, hepc.HepaStatus, encId, hepcDt, location_id, visitId);
            HepCCodedIf(od, personId, OpenMRSConcepts.Obs_HepC_TreatEligibility, OpenMRSConcepts.HepCTreatEligConceptDict, hepc.TreatElig, encId, hepcDt, location_id, visitId);
            if (hepc.TBStatus != 0)
                HepCCoded(od, personId, OpenMRSConcepts.Obs_HepC_TB_Status, OpenMRSConcepts.Obs_HepC_TB_Infection, encId, hepcDt, location_id, visitId);
            #endregion

            #region Previous treatment history (obs group 163786)
            bool hasPrev = OpenMRSConcepts.HepCPreTreatStatusConceptDict.ContainsKey(hepc.PreTreatmentStatus)
                        || OpenMRSConcepts.HepCRegimenConceptDict.ContainsKey(hepc.PreRegi)
                        || OpenMRSConcepts.HepCDosageConceptDict.ContainsKey(hepc.PreDosage)
                        || OpenMRSConcepts.HepCTreatOutcomeConceptDict.ContainsKey(hepc.PreTreatoutcome);
            if (hasPrev)
            {
                int g = HepCGroup(od, personId, OpenMRSConcepts.Obs_HepC_PrevTreat_Group, encId, hepcDt, location_id, visitId);
                HepCCodedIf(od, personId, OpenMRSConcepts.Obs_HepC_PreTreatStatus, OpenMRSConcepts.HepCPreTreatStatusConceptDict, hepc.PreTreatmentStatus, encId, hepcDt, location_id, visitId, g);
                HepCText(od, personId, OpenMRSConcepts.Obs_HepC_Regimen, OpenMRSConcepts.HepCRegimenConceptDict[hepc.IniTreatRegi], encId, hepcDt, location_id, visitId, g);
                HepCText(od, personId, OpenMRSConcepts.Obs_HepC_Dosage, OpenMRSConcepts.HepCDosageConceptDict[hepc.PreDosage], encId, hepcDt, location_id, visitId, g);
                HepCCodedIf(od, personId, OpenMRSConcepts.Obs_HepC_TreatOutcome, OpenMRSConcepts.HepCTreatOutcomeConceptDict, hepc.PreTreatoutcome, encId, hepcDt, location_id, visitId, g);
            }
            #endregion

            #region Treatment initiation (obs group 163787)
            bool hasInit = hepc.TreatIniDate.HasValue
                        || !string.IsNullOrWhiteSpace(hepc.HepCTreatRegNo)
                        || OpenMRSConcepts.HepCRegimenConceptDict.ContainsKey(hepc.IniTreatRegi)
                        || OpenMRSConcepts.HepCDosageConceptDict.ContainsKey(hepc.IniDosage)
                        || OpenMRSConcepts.HepCDurationConceptDict.ContainsKey(hepc.IniTreaDuration)
                        || !string.IsNullOrWhiteSpace(hepc.TreatRemark);
            if (hasInit)
            {
                int g = HepCGroup(od, personId, OpenMRSConcepts.Obs_HepC_TreatInit_Group, encId, hepcDt, location_id, visitId);
                HepCDate(od, personId, OpenMRSConcepts.Obs_HepC_TreatInitDate, hepc.TreatIniDate, encId, hepcDt, location_id, visitId, g);
                HepCText(od, personId, OpenMRSConcepts.Obs_HepC_Regimen, OpenMRSConcepts.HepCRegimenConceptDict[hepc.IniTreatRegi], encId, hepcDt, location_id, visitId, g);
                HepCText(od, personId, OpenMRSConcepts.Obs_HepC_Dosage, OpenMRSConcepts.HepCDosageConceptDict[hepc.IniDosage], encId, hepcDt, location_id, visitId, g);
                HepCText(od, personId, OpenMRSConcepts.Obs_HepC_InitDuration, OpenMRSConcepts.HepCDurationConceptDict[hepc.IniTreaDuration], encId, hepcDt, location_id, visitId, g);
                HepCText(od, personId, OpenMRSConcepts.Obs_HepC_Remark, hepc.TreatRemark, encId, hepcDt, location_id, visitId, g);
            }
            #endregion

            #region HCV treatment outcome (obs group 163788, incl. side effects)
            bool anySideEffect = hepc.Fatigue || hepc.Headache || hepc.Diarrhoea || hepc.Nausea
                              || hepc.Poor_Appetite || hepc.Pruritus || hepc.Rash || hepc.Insomnia || hepc.Muscle_Pain;
            bool hasOut = hepc.TreatCompDate.HasValue
                        || OpenMRSConcepts.HepCVlTestConceptDict.ContainsKey(hepc.HCV_VL_Test)
                        || hepc.TreatOutDate.HasValue
                        || OpenMRSConcepts.HepCTreatOutcomeConceptDict.ContainsKey(hepc.TreatOutcome)
                        || !string.IsNullOrWhiteSpace(hepc.TreatOutRemark)
                        || anySideEffect;
            if (hasOut)
            {
                int g = HepCGroup(od, personId, OpenMRSConcepts.Obs_HepC_TreatOutcome_Group, encId, hepcDt, location_id, visitId);
                HepCDate(od, personId, OpenMRSConcepts.Obs_HepC_TreatCompDate, hepc.TreatCompDate, encId, hepcDt, location_id, visitId, g);
                HepCCodedIf(od, personId, OpenMRSConcepts.Obs_HepC_VLTest, OpenMRSConcepts.HepCVlTestConceptDict, hepc.HCV_VL_Test, encId, hepcDt, location_id, visitId, g);
                HepCDate(od, personId, OpenMRSConcepts.Obs_HepC_TreatOutDate, hepc.TreatOutDate, encId, hepcDt, location_id, visitId, g);
                HepCCodedIf(od, personId, OpenMRSConcepts.Obs_HepC_TreatOutcome, OpenMRSConcepts.HepCTreatOutcomeConceptDict, hepc.TreatOutcome, encId, hepcDt, location_id, visitId, g);
                HepCText(od, personId, OpenMRSConcepts.Obs_HepC_Remark, hepc.TreatOutRemark, encId, hepcDt, location_id, visitId, g);

                // Side effects (multi coded answers under the outcome group)
                int se = OpenMRSConcepts.Obs_HepC_SideEffect;
                HepCSelect(od, personId, se, hepc.Fatigue, OpenMRSConcepts.OV_HepC_SE_Fatigue, encId, hepcDt, location_id, visitId, g);
                HepCSelect(od, personId, se, hepc.Headache, OpenMRSConcepts.OV_HepC_SE_Headache, encId, hepcDt, location_id, visitId, g);
                HepCSelect(od, personId, se, hepc.Diarrhoea, OpenMRSConcepts.OV_HepC_SE_Diarrhoea, encId, hepcDt, location_id, visitId, g);
                HepCSelect(od, personId, se, hepc.Nausea, OpenMRSConcepts.OV_HepC_SE_Nausea, encId, hepcDt, location_id, visitId, g);
                HepCSelect(od, personId, se, hepc.Poor_Appetite, OpenMRSConcepts.OV_HepC_SE_PoorAppetite, encId, hepcDt, location_id, visitId, g);
                HepCSelect(od, personId, se, hepc.Pruritus, OpenMRSConcepts.OV_HepC_SE_Pruritus, encId, hepcDt, location_id, visitId, g);
                HepCSelect(od, personId, se, hepc.Rash, OpenMRSConcepts.OV_HepC_SE_Rash, encId, hepcDt, location_id, visitId, g);
                HepCSelect(od, personId, se, hepc.Insomnia, OpenMRSConcepts.OV_HepC_SE_Insomnia, encId, hepcDt, location_id, visitId, g);
                HepCSelect(od, personId, se, hepc.Muscle_Pain, OpenMRSConcepts.OV_HepC_SE_MusclePain, encId, hepcDt, location_id, visitId, g);
            }
            #endregion
        }
        // maps a ComboBox int value to a concept id, or null if not present / not selected
        private int? CodedOrNull(Dictionary<int, int> dict, int value)
        {
            if (dict != null && dict.ContainsKey(value)) return dict[value];
            return null;
        }
        // creates an obs-group parent and returns its obs_id
        private int HepCGroup(OpenMRSContext od, int personId, int groupConcept, int encId, DateTime dt, int loc, int? visitId=null)
        {
            var g = new ObsModel(personId, groupConcept, encId, dt, loc, visitId);
            od.Obs.Add(g);
            od.SaveChanges();
            return g.obs_id;
        }
        private ObsModel HepCCoded(OpenMRSContext od, int personId, int concept, int valueCoded, int encId, DateTime dt, int loc, int? visitId = null, int? groupId = null)
        {
            var o = new ObsModel(personId, concept, encId, dt, loc, visitId);
            o.value_coded = valueCoded;
            if (groupId.HasValue) o.obs_group_id = groupId.Value;
            od.Obs.Add(o);
            od.SaveChanges();
            return o;
        }
        // coded obs only if the local value maps to a concept (skips blank/unset combo options)
        private void HepCCodedIf(OpenMRSContext od, int personId, int concept, Dictionary<int, int> dict, int value, int encId, DateTime dt, int loc, int? visitId = null, int? groupId = null)
        {
            if (dict != null && dict.ContainsKey(value))
                HepCCoded(od, personId, concept, dict[value], encId, dt, loc, visitId, groupId);
        }
        // multi-select: if flag is true, add the coded answer under the question concept
        private void HepCSelect(OpenMRSContext od, int personId, int questionConcept, bool flag, int answerConcept, int encId, DateTime dt, int loc, int? visitId = null, int? groupId = null)
        {
            if (!flag) return;
            HepCCoded(od, personId, questionConcept, answerConcept, encId, dt, loc, visitId, groupId);
        }
        private void HepCDate(OpenMRSContext od, int personId, int concept, DateTime? value, int encId, DateTime dt, int loc, int? visitId = null, int? groupId = null)
        {
            if (!value.HasValue) return;
            var o = new ObsModel(personId, concept, encId, dt, loc, visitId);
            o.value_datetime = value.Value;
            if (groupId.HasValue) o.obs_group_id = groupId.Value;
            od.Obs.Add(o);
            od.SaveChanges();
        }
        private void HepCNumeric(OpenMRSContext od, int personId, int concept, Decimal? value, int encId, DateTime dt, int loc, int? visitId = null)
        {
            if (!value.HasValue) return;
            var o = new ObsModel(personId, concept, encId, dt, loc, visitId);
            o.value_numeric = value;
            od.Obs.Add(o);
            od.SaveChanges();
        }
        private void HepCText(OpenMRSContext od, int personId, int concept, string value, int encId, DateTime dt, int loc, int? visitId = null, int? groupId = null)
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            var o = new ObsModel(personId, concept, encId, dt, loc, visitId);
            o.value_text = value.Trim();
            if (groupId.HasValue) o.obs_group_id = groupId.Value;
            od.Obs.Add(o);
            od.SaveChanges();
        }
        // grouped serology test: header + (coded OR text) result + test date + result date + remark
        private void AddSerology(OpenMRSContext od, int personId, int encId, DateTime dt, int loc,
            int groupConcept, int resultConcept, int? resultCoded, string resultText,
            DateTime? testDate, DateTime? resultDate, string remark, int? visitId = null)
        {
            if (!resultCoded.HasValue && string.IsNullOrWhiteSpace(resultText)
                && !testDate.HasValue && !resultDate.HasValue && string.IsNullOrWhiteSpace(remark))
                return;

            int gid = HepCGroup(od, personId, groupConcept, encId, dt, loc, visitId);

            if (resultCoded.HasValue)
                HepCCoded(od, personId, resultConcept, resultCoded.Value, encId, dt, loc, visitId, gid);
            else
                HepCText(od, personId, resultConcept, resultText, encId, dt, loc, visitId, gid);

            HepCDate(od, personId, OpenMRSConcepts.Obs_HepC_TestDate, testDate, encId, dt, loc, visitId, gid);
            HepCDate(od, personId, OpenMRSConcepts.Obs_HepC_ResultDate, resultDate, encId, dt, loc, visitId, gid);
            HepCText(od, personId, OpenMRSConcepts.Obs_HepC_Remark, remark, encId, dt, loc, visitId, gid);
        }
        public decimal? ParseDecimal(string value)
        {
            return decimal.TryParse(value, out var result) ? result : (decimal?)null;
        }
    }
}
