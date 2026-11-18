using NLog;
using OfficeOpenXml;
using OpenMRSLite.DAL;
using OpenMRSLite.Dialogs;
using OpenMRSLite.Models.Local;
using OpenMRSLite.Models.OpenMRS;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace OpenMRSLite.Helpers.OpenMRS
{
    public class ViralLoadImporter
    {
        private static Logger logger = LogManager.GetCurrentClassLogger();
        ImportDialog gui;

        public ViralLoadImporter(ImportDialog owner)
        {
            this.gui = owner;
        }
        public void Import(ImportDialog dialog, string fileName, string siteName)
        {
            FileInfo fi = new FileInfo(fileName);
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            GlobalVars.loadRevDicts();

            using (var p = new ExcelPackage(fi))
            {
                ExcelWorksheet pws = p.Workbook.Worksheets[0];
                Console.WriteLine($"Patients Rows: {pws.Dimension.End.Row} | Cols: {pws.Dimension.End.Column}");
                List<ViralLoadModel> pts = ViralLoadModel.ToList(pws);

                Task.Run(() =>
                {
                    try
                    {

                        using (var od = new OpenMRSContext())
                        {
                            var location_id = 0;
                            var location_value = od.GlobalProperty.Where(x => x.property == OpenMRSCodes.GP_Location).Select(x => x.property_value).FirstOrDefault();
                            location_id = int.Parse(location_value);

                            var allPatients = od.PatientDetails.ToList();
                            var sql = from pt in pts
                                      join localPt in allPatients on pt.artId equals localPt.art_id into allPts
                                      from finalPt in allPts.DefaultIfEmpty()
                                      select new { pt, finalPt };
                            var ptList = sql.Select(
                            x =>
                            {
                                ViralLoadModel vl = x.pt;
                                if (x.finalPt != null)
                                    vl.patientId = x.finalPt.patient_id;
                                return vl;
                            }
                            ).ToList();

                            var totalPt = ptList.Count();
                            var pValue = 0;
                            gui.Dispatcher.Invoke(new Action(delegate ()
                            {
                                gui.pbar.Maximum = totalPt;
                                gui.lblProgress.Content = string.Format("{0}/{1}", 0, totalPt);
                            }));

                            var ids = ptList.Select(x => x.patientId).ToList();

                            var allVisitDetails = od.VisitDetails.Where(x => ids.Contains(x.patient_id)).ToList();
                            var allVisits = od.Visits.Where(x => ids.Contains(x.patient_id)).ToList();
                            var allEncounters = od.Encounters.Where(x => ids.Contains(x.patient_id)).ToList();
                            var allObs = od.Obs.Where(x => ids.Contains(x.person_id)).ToList();

                            logger.Info("Starting import VL results to OpenMRS...");
                            foreach (var pt in ptList)
                            {
                                Console.WriteLine(pt.patientId + ", " + pt.artId);
                                VisitDetailModel vd = allVisitDetails.Where(x => x.patient_id == pt.patientId && x.visit_date.Date <= pt.visitDate.Date).OrderByDescending(x=> x.visit_date).FirstOrDefault();
                                if (vd != null)
                                {
                                    vd.vl = pt.results + "";
                                    vd.vl_undetectable = pt.vlDetection;
                                    vd.vl_plateform = pt.plateform;
                                    vd.vl_collection_date = pt.collectionDate;
                                    vd.vl_result_date = pt.resultDate;
                                    vd.date_changed = DateTime.Now;
                                    od.Entry(vd).State = EntityState.Modified;
                                    od.SaveChanges();

                                    Models.OpenMRS.VisitModel vt = allVisits.Where(x => x.visit_id == vd.visit_id && x.voided == false).FirstOrDefault();

                                    // check lab order first
                                    EncounterModel orderEn = allEncounters.Where(x => x.visit_id == vt.visit_id
                                        && x.encounter_type == OpenMRSCodes.ET_Lab_Order && x.form_id == OpenMRSCodes.FORM_Lab_Order && x.voided == false).FirstOrDefault();

                                    if (orderEn == null)
                                    {
                                        orderEn = new EncounterModel(vt.patient_id, OpenMRSCodes.ET_Lab_Order, vt.date_started, location_id, vt.visit_id, OpenMRSCodes.FORM_Lab_Order);
                                        od.Encounters.Add(orderEn);
                                        od.SaveChanges();
                                        var consultEntPro = new EncounterProviderModel(orderEn.encounter_id);
                                        od.EncounterProviders.Add(consultEntPro);
                                        od.SaveChanges();
                                    }

                                    ObsModel vlObs = allObs.Where(x => x.encounter_id == orderEn.encounter_id && x.concept_id == OpenMRSConcepts.Obs_Lab_Order && x.value_coded == OpenMRSConcepts.Obs_Lab_VL && x.voided == false).FirstOrDefault();
                                    if (vlObs == null)
                                    {
                                        ObsModel vlOrder = new ObsModel(vt.patient_id, OpenMRSConcepts.Obs_Lab_Order, orderEn.encounter_id, vt.date_started, location_id, vt.visit_id, OpenMRSConcepts.Obs_Lab_VL);
                                        od.Obs.Add(vlOrder);
                                    }
                                    // end order

                                    // result
                                    EncounterModel en = allEncounters.Where(x => x.visit_id == vt.visit_id && x.form_id is null && x.encounter_type == OpenMRSCodes.ET_Lab_Result && x.voided == false).FirstOrDefault();
                                    if (en == null)
                                    {
                                        en = new EncounterModel(vt.patient_id, OpenMRSCodes.ET_Lab_Result, vt.date_started, location_id, vt.visit_id);
                                        od.Encounters.Add(en);
                                        od.SaveChanges();
                                        var consultEntPro = new EncounterProviderModel(en.encounter_id);
                                        od.EncounterProviders.Add(consultEntPro);
                                        od.SaveChanges();
                                    }

                                    ObsModel obs = allObs.Where(x => x.encounter_id == en.encounter_id && x.concept_id == OpenMRSConcepts.Obs_Lab_VL && x.voided == false).FirstOrDefault();
                                    if (obs != null)
                                    {
                                        obs.value_numeric = pt.results;
                                        obs.value_text = string.Concat(pt.vlDetection, "|", pt.plateform);
                                        obs.collection_datetime = pt.collectionDate;
                                        obs.actual_collection_datetime = pt.collectionDate;
                                        obs.value_datetime = pt.resultDate;
                                        od.Entry(obs).State = EntityState.Modified;
                                    }
                                    else
                                    {
                                        obs = new ObsModel(vt.patient_id, OpenMRSConcepts.Obs_Lab_VL, en.encounter_id, vt.date_started, location_id, vt.visit_id);
                                        obs.value_numeric = pt.results;
                                        obs.value_text = string.Concat(pt.vlDetection, "|", pt.plateform);
                                        obs.collection_datetime = pt.collectionDate;
                                        obs.actual_collection_datetime = pt.collectionDate;
                                        obs.value_datetime = pt.resultDate;
                                        od.Obs.Add(obs);
                                    }
                                    od.SaveChanges();
                                    logger.Info("VL result for Visit : " + pt.visitDate.Date + " is imported.");
                                }
                                else
                                {
                                    logger.Info("Visit : " + pt.visitDate.Date + " is not found.");
                                }
                                pValue++;
                                gui.Dispatcher.Invoke(new Action(delegate ()
                                {
                                    gui.pbar.Value = pValue;
                                    gui.lblProgress.Content = string.Format("{0}/{1}", pValue, totalPt);
                                }));
                            }
                            logger.Info(" VL results are successfully imported!");
                            MessageBox.Show("Viral load results are successfully imported.", "Viral Load Import");
                        }
                    }
                    catch (Exception ex)
                    {
                        logger.Info(ex.ToString(), "Viral Load Import Error");
                        MessageBox.Show(ex.ToString(), "Viral Load Import Error");
                    }
                    finally
                    {
                        gui.Dispatcher.Invoke(new Action(delegate ()
                        {
                            gui.pbar.Visibility = System.Windows.Visibility.Hidden;
                            gui.lblProgress.Content = "";
                            gui.btnVlImport.IsEnabled = true;
                        }));
                    }
                });
            }
        }

    }
}
