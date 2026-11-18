using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using OpenMRSLite.Models.Local;
using OpenMRSLite.Models.OpenMRS;
using OpenMRSLite.Dialogs;
using OpenMRSLite.DAL;
using System.Windows;

namespace OpenMRSLite.Helpers.OpenMRS
{
    public class OpenMRSRollback
    {
        public OpenMRSRollback()
        {

        }

        public void Rollback(ImportDialog dialog)
        {
            dialog.Dispatcher.Invoke(new Action(delegate ()
            {
                dialog.pbar.Visibility = Visibility.Visible;
            }));
            GlobalVars.loadRevDicts();
            Task.Run(() =>
            {
                using (var od = new OpenMRSContext())
                {
                    var pts = od.PatientDetails.ToList();
                    var visits = od.VisitDetails.ToList();
                    var dops = od.DrugOrderProcess.ToList();
                    var enList =  od.Encounters.Where(x => x.encounter_type == GlobalVars.HIV_ENROLLMENT_EN && x.form_id == GlobalVars.ART_HISTORY_FORM && x.voided == false).Select(x=>x.encounter_id).ToList();
                    
                    var obsList = od.Obs.Where(x => x.encounter_id.HasValue && enList.Contains(x.encounter_id.Value) && GlobalVars.ART_HISTORY_CONCEPTS.Contains(x.concept_id) && x.voided == false).ToList();
                    
                    List<Models.Local.PatientModel> localPatients = new List<Models.Local.PatientModel>();
                    List<Models.Local.VisitModel> localVisits = new List<Models.Local.VisitModel>();

                    int count = 0;
                    dialog.Dispatcher.Invoke(new Action(delegate ()
                    {
                        dialog.pbar.Maximum = pts.Count;
                    }));

                    foreach (var pt in pts)
                    {
                        var localPt = new Models.Local.PatientModel(pt);
                        localPt.Visits = new List<Models.Local.VisitModel>();
                        localPt.Outcomes = new List<OutcomeModel>();
                        localPt.ARTHistories = new List<ArtHistoryModel>();

                        var ptVisits = visits.Where(x => x.patient_id == pt.patient_id).OrderBy(x => x.visit_date);
                        foreach (var v in ptVisits)
                        {
                            var visitDops = dops.Where(x => x.visit_id == v.visit_id).ToList();
                            var LocalVisit = new Models.Local.VisitModel(v, visitDops);
                            var localOutcome = new OutcomeModel(v);
                            localVisits.Add(LocalVisit);
                            localPt.Visits.Add(LocalVisit);
                            if (localOutcome.OutcomeType > 0)
                                localPt.Outcomes.Add(localOutcome);
                        }

                        var artObs = obsList.Where(x => x.person_id == pt.patient_id).OrderBy(x => x.obs_group_id).ToList();
                        if(artObs.Count > 0)
                        {
                            ArtHistoryModel history = new ArtHistoryModel();
                            //history.PatientId = pt.patient_id;
                            var tempGp = artObs[0].obs_group_id;
                            foreach (var art in artObs)
                            {
                                if(tempGp == art.obs_group_id)
                                {
                                    history = GetHistories(history, art);
                                }
                                else
                                {
                                    localPt.ARTHistories.Add(history);
                                    history = new ArtHistoryModel();
                                    tempGp = art.obs_group_id;
                                    history = GetHistories(history, art);
                                }
                            }
                            localPt.ARTHistories.Add(history);
                        }
                        

                        localPatients.Add(localPt);
                        count++;
                        dialog.Dispatcher.Invoke(new Action(delegate ()
                        {
                            dialog.pbar.Value = count;
                        }));
                    }

                    var db = LocalDb.Instance.db;
                    db.RunInTransaction(() =>
                    {
                        foreach (var pt in localPatients)
                        {
                            db.InsertOrReplace(pt);
                            foreach (var v in pt.Visits)
                            {
                                v.PatientId = pt.PatientId.Value;
                                db.InsertOrReplace(v);
                            }

                            foreach (var rec in pt.Outcomes)
                            {
                                rec.PatientId = pt.PatientId.Value;
                                db.InsertOrReplace(rec);
                            }

                            foreach (var rec in pt.ARTHistories)
                            {
                                rec.PatientId = pt.PatientId.Value;
                                db.InsertOrReplace(rec);
                            }
                        }
                    });
                }
                dialog.Dispatcher.Invoke(new Action(delegate ()
                {
                    dialog.pbar.Visibility = Visibility.Hidden;
                }));
                MessageBox.Show("Migration from OpenMRS is completed", "OpenMRS Migration");
            });           
        }

        public ArtHistoryModel GetHistories(ArtHistoryModel history, ObsModel art)
        {
            if (art.concept_id == OpenMRSConcepts.Obs_Prev_ART_Regimen)
            {
                history.ArtDrug = ARTRegimenHelper.RevArtConceptDict[art.value_coded.Value];
            }
            else if (art.concept_id == OpenMRSConcepts.Obs_Prev_ART_Regimen_Type)
            {
                history.ArtLine = GlobalVars.RevArtLineConceptDict[art.value_coded.Value];
            }
            else if (art.concept_id == OpenMRSConcepts.Obs_Prev_ART_Place)
            {
                history.ArtPlace = GlobalVars.RevPrevARTPlaceConceptDict[art.value_coded.Value];
            }
            else if (art.concept_id == OpenMRSConcepts.Obs_Prev_ART_Start_Date)
            {
                history.ArtStartDt = art.value_datetime;
            }
            else if (art.concept_id == OpenMRSConcepts.Obs_Prev_ART_End_Date)
            {
                history.ArtEndDt = art.value_datetime;
            }
            return history;
        }
    }
}
