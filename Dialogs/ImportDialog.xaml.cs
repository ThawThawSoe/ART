using Microsoft.Win32;
using OpenMRSLite.DAL;
using OpenMRSLite.Models.Local;
using SQLite;
using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using OpenMRSLite.Helpers;
using OpenMRSLite.Helpers.OpenMRS;
using System.Linq;
using OpenMRSLite.Helpers.PSI;
using System.Collections.Generic;
using System.Diagnostics;
using OpenMRSLite.Helpers.Import;
using System.Text;
using System.Data.Entity;

namespace OpenMRSLite.Dialogs
{
    /// <summary>
    /// Interaction logic for ImportDialog.xaml
    /// </summary>
    public partial class ImportDialog : Window
    {
        private static readonly NLog.Logger logger = NLog.LogManager.GetCurrentClassLogger();

        public ImportDialog()
        {
            InitializeComponent();
            pbar.Visibility = Visibility.Hidden;
            if (GlobalConst.MultipleSite)
            {
                comboReportSite.ItemsSource = LocationModel.getSites();
                comboReportSite.DisplayMemberPath = "Name";
                comboReportSite.SelectedValuePath = "Name";
            }
            else
            {
                lblReportSite.Visibility = Visibility.Hidden;
                comboReportSite.Visibility = Visibility.Hidden;
            }
        }

        private void btnImportV2_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog();
            var siteName = comboReportSite.SelectedValue == null ? "" : comboReportSite.SelectedValue.ToString();
            dialog.InitialDirectory = Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.Desktop));
            dialog.DefaultExt = ".db";
            dialog.Filter = "Legacy Data Files|*.db|All Files|*.*";
            dialog.Multiselect = false;

            if (dialog.ShowDialog() == true)
            {
                Task.Run(() =>
                {
                    ImportV2Data(dialog.FileName, siteName);
                });
            }
        }
        private void btnImportV3_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog();
            var siteName = comboReportSite.SelectedValue == null ? "" : comboReportSite.SelectedValue.ToString();
            dialog.InitialDirectory = Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.Desktop));
            dialog.DefaultExt = ".db3";
            dialog.Filter = "OpenMRS Lite Data Files|*.db3|All Files|*.*";
            dialog.Multiselect = false;

            if (dialog.ShowDialog() == true)
            {
                Task.Run(() =>
                {
                    ImportV3Data(dialog.FileName, siteName);
                });
            }
        }

        // Adds everything from a local_v3.db3 (or another local_v5.db3) into the
        // database this installation has open. See LiteDbImporter for what is
        // copied and why.
        private void ImportV3Data(string fileName, string siteName = "")
        {
            // Never import a database into itself - every patient would be skipped
            // as a duplicate at best.
            if (string.Equals(Path.GetFullPath(fileName), Path.GetFullPath(GlobalConst.LocalDbPath),
                              StringComparison.OrdinalIgnoreCase))
            {
                this.Dispatcher.Invoke(new Action(() =>
                    MessageBox.Show(this, "That is the database this application already has open.",
                                    "Data Import", MessageBoxButton.OK, MessageBoxImage.Warning)));
                return;
            }

            // Looked at before anything is written: an empty or damaged file is
            // refused, and patients of another facility are not mixed into this
            // database without the operator saying so.
            var importer = new LiteDbImporter(LocalDb.Instance.db);
            LiteImportCheck check;
            try
            {
                check = importer.Check(fileName);
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Could not read " + fileName + " for import.");
                this.Dispatcher.Invoke(new Action(() =>
                    MessageBox.Show(this, "This file could not be read as an OpenMRS Lite database:\n\n" + ex.Message,
                                    "Data Import", MessageBoxButton.OK, MessageBoxImage.Error)));
                return;
            }

            if (check.Problem != null)
            {
                logger.Warn("Import of " + fileName + " refused: " + check.Problem.Replace("\n", " "));
                this.Dispatcher.Invoke(new Action(() =>
                    MessageBox.Show(this, check.Problem, "Data Import", MessageBoxButton.OK, MessageBoxImage.Warning)));
                return;
            }

            if (check.DifferentSite && !GlobalConst.MultipleSite)
            {
                var go = (bool)this.Dispatcher.Invoke(new Func<bool>(() => MessageBox.Show(this,
                    "This database is " + LiteImportCheck.Site(check.TargetSiteName, check.TargetSiteCode) +
                    " and already has " + check.TargetPatients + " patient(s).\n\n" +
                    "The file is " + LiteImportCheck.Site(check.SourceSiteName, check.SourceSiteCode) +
                    ", with " + check.SourcePatients + " patient(s).\n\n" +
                    "If you continue, its patients are added to this database and belong to " +
                    LiteImportCheck.Site(check.TargetSiteName, check.TargetSiteCode) +
                    " from then on - in reports, and when synced to the hub.\n\n" +
                    "To keep them as their own facility, import the file into a new, empty database instead.\n\n" +
                    "Add them to this database?",
                    "Data Import - different site", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes));
                if (!go) return;
            }

            this.Dispatcher.Invoke(new Action(delegate ()
            {
                pbar.Visibility = Visibility.Visible;
                pbar.Value = 0;
            }));

            try
            {
                var result = importer.Import(fileName, siteName, (done, total) =>
                    this.Dispatcher.BeginInvoke(new Action(delegate ()
                    {
                        pbar.Maximum = total;
                        pbar.Value = done;
                    })));

                LocalDb.Instance.InitData();

                // The site may have just been taken from the file; the cached copies
                // everything else reads are refreshed from the database.
                ConfigurationModel.getCurrentSiteName();
                ConfigurationModel.getCurrentSiteCode();
                ConfigurationModel.getMultipleSite();

                this.Dispatcher.Invoke(new Action(() =>
                    MessageBox.Show(this, result.Describe(), "Data Import",
                                    MessageBoxButton.OK, MessageBoxImage.Information)));
            }
            catch (Exception ex)
            {
                // Runs on a background task: without this an exception vanished and
                // the user was left with an import that silently did nothing.
                logger.Error(ex, "Import from " + fileName + " failed.");
                this.Dispatcher.Invoke(new Action(() =>
                    MessageBox.Show(this, "The import failed and nothing was added:\n\n" + ex.Message,
                                    "Data Import", MessageBoxButton.OK, MessageBoxImage.Error)));
            }
            finally
            {
                this.Dispatcher.Invoke(new Action(delegate ()
                {
                    pbar.Visibility = Visibility.Hidden;
                }));
            }
        }
        private void ImportV2Data(string fileName, string siteName = "")
        {
            var source = new SQLiteConnection(fileName);
            var db = LocalDb.Instance.db;
            var allSourcePatients = source.Table<Models.V2.PatientModel>();
            int i = 0;
            this.Dispatcher.Invoke(new Action(delegate ()
            {
                pbar.Visibility = Visibility.Visible;
                pbar.Maximum = allSourcePatients.Count();
            }));
            db.RunInTransaction(() =>
            {
                foreach (var opt in allSourcePatients)
                {
                    var pt = new PatientModel(opt);
                    if (GlobalConst.MultipleSite)
                        pt.SiteName = siteName;

                    db.Insert(pt);
                    int pid = pt.PatientId.Value;

                    // Outcomes
                    if (opt.OutcomeType > 0)
                    {
                        var outcome = new OutcomeModel(opt);
                        outcome.PatientId = pid;
                        db.Insert(outcome);
                        if (outcome.OutcomeType == GlobalVars.EOF_Death)
                            pt.CurrentStatus = GlobalVars.STATUS_DEATH;
                        else if (outcome.OutcomeType == GlobalVars.EOF_TransferOut)
                            pt.CurrentStatus = GlobalVars.STATUS_TOUT;
                    }

                    // ART History
                    var histories = source.Table<Models.V2.ARTHistoryModel>().Where(x => x.PatientID == opt.PatientID);
                    foreach (var hist in histories)
                    {
                        hist.PatientID = pid;
                        var history = new ArtHistoryModel(hist);
                        pt.ArtHistoryType = hist.ARTType;
                        db.Insert(history);
                    }

                    // Family History
                    var fams = source.Table<Models.V2.FamilyHistoriesModel>().Where(x => x.PatientID == opt.PatientID);
                    foreach (var fam in fams)
                    {
                        fam.PatientID = pid;
                        var family = new FamilyHistoryModel(fam);
                        db.Insert(family);
                    }

                    // Visits
                    var vs = source.Table<Models.V2.VisitModel>().Where(x => x.PatientID == opt.PatientID).OrderBy(x => x.VisitDt).ToList();
                    DateTime? prevAppointDt = null;
                    foreach (var v in vs)
                    {
                        v.PatientID = pid;
                        var visit = new VisitModel(v);
                        if (prevAppointDt.HasValue && prevAppointDt.Value.AddDays(GlobalVars.LFU_COUNT) < visit.VisitDt)
                        {
                            var lfu = new OutcomeModel();
                            lfu.PatientId = pid;
                            lfu.OutcomeType = GlobalVars.EOF_LFU;
                            lfu.OutcomeDt = prevAppointDt.Value.AddDays(GlobalVars.LFU_COUNT);
                            lfu.OutcomeReportDt = lfu.OutcomeDt;
                            db.Insert(lfu);
                            System.Diagnostics.Debug.WriteLine($"LFU for patient:{opt.NapID}");
                            if (visit.ArtChangeType == GlobalVars.ART_Tx)
                                visit.ArtChangeType = GlobalVars.ART_RESTART;
                            else if (visit.ArtChangeType == GlobalVars.ART_SUB)
                                visit.ArtChangeType = GlobalVars.ART_RESTART_SUB;
                            else if (visit.ArtChangeType == GlobalVars.ART_SWITCH)
                                visit.ArtChangeType = GlobalVars.ART_RESTART_SWITCH;
                        }
                        db.Insert(visit);

                        // ART Initiate
                        if (!pt.ArtStartDt.HasValue && visit.ArtDrugCombined != null && visit.ArtDrugCombined.Length > 0)
                        {
                            pt.ArtStartDt = visit.VisitDt;
                            pt.ArtStartRegimen = visit.ArtDrugCombined ?? "";
                            pt.CurrentArtLine = 1;
                            pt.CurrentArtRegimen = visit.ArtDrugCombined ?? "";
                        }
                        else if (visit.ArtDrugCombined != null && visit.ArtDrugCombined.Length > 0 && visit.ArtDrugCombined != pt.CurrentArtRegimen)
                        {
                            pt.CurrentArtRegimen = visit.ArtDrugCombined;
                            pt.LastChangedArtDt = visit.VisitDt;
                            if (visit.ArtChangeType != 0 && visit.ArtChangeType != GlobalVars.ART_PRE && visit.ArtChangeType != GlobalVars.ART_Tx)
                            {
                                pt.LastChangedType = visit.ArtChangeType;
                                pt.LastChangedReason = visit.ArtReason;
                                if (visit.ArtChangeType == GlobalVars.ART_SWITCH || visit.ArtChangeType == GlobalVars.ART_RESTART_SWITCH)
                                    pt.CurrentArtLine++;
                            }
                            else
                            {
                                pt.LastChangedType = GlobalVars.ART_SUB;
                                pt.LastChangedReason = 6;   // Others
                            }
                        }
                        else if (visit.ArtChangeType == GlobalVars.ART_STOP)
                        {
                            pt.CurrentArtRegimen = "";
                            pt.LastChangedType = visit.ArtChangeType;
                            pt.LastChangedReason = visit.ArtReason;
                        }

                        // First Visit
                        if (!prevAppointDt.HasValue)
                        {
                            if (visit.CD4.HasValue)
                            {
                                pt.BaselineCd4Result = visit.CD4.Value;
                                pt.BaselineCd4Dt = visit.CD4ResultDt;
                                pt.RecentCd4Result = visit.CD4.Value;
                                pt.RecentCd4Dt = visit.CD4ResultDt;
                            }

                            if (visit.VL.HasValue)
                            {
                                pt.BaselineVlResult = visit.VL.Value;
                                pt.BaselineVlDt = visit.VLResultDt;
                                pt.RecentVlResult = visit.VL.Value;
                                pt.RecentVlDt = visit.VLResultDt;
                            }
                        }

                        if (visit.CD4.HasValue)
                        {
                            pt.RecentCd4Result = visit.CD4.Value;
                            pt.RecentCd4Dt = visit.CD4ResultDt;
                        }

                        if (visit.VL.HasValue)
                        {
                            pt.RecentVlResult = visit.VL.Value;
                            pt.RecentVlDt = visit.VLResultDt;
                        }
                        prevAppointDt = visit.NextVisitDt;
                    }

                    var now = DateTime.Now;

                    if (pt.CurrentStatus == GlobalVars.STATUS_UNKNOWN)
                    {
                        if (prevAppointDt.HasValue && prevAppointDt.Value <= now)
                            pt.CurrentStatus = GlobalVars.STATUS_REGULAR;
                        else if (prevAppointDt.HasValue && prevAppointDt.Value.AddDays(GlobalVars.LFU_COUNT) < now.Date)
                            pt.CurrentStatus = GlobalVars.STATUS_MISSING;
                        else if (prevAppointDt.HasValue && prevAppointDt.Value.AddDays(GlobalVars.LFU_COUNT) >= now.Date)
                            pt.CurrentStatus = GlobalVars.STATUS_LFU;
                    }

                    db.InsertOrReplace(pt);
                    i++;
                    this.Dispatcher.Invoke(new Action(delegate ()
                    {
                        pbar.Value = i;
                    }));
                }
            });            
            this.Dispatcher.Invoke(new Action(delegate ()
            {
                pbar.Visibility = Visibility.Hidden;
            }));
            var ldb = LocalDb.Instance;
            ldb.InitData();
            MessageBox.Show("All patients are successfully migrated.", "Version Migration");
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            DialogResult = true;
        }

        private void btnOpenMRSImport_Click(object sender, RoutedEventArgs e)
        {
            var openmrs = new OpenMRSRollback();
            openmrs.Rollback(this);
        }

        private void btnHTYFix_Click(object sender, RoutedEventArgs e)
        {
            var db = LocalDb.Instance.db;
            var allPatients = db.Table<PatientModel>();
            db.RunInTransaction(() => {
                foreach (var pt in allPatients)
                {
                    if (pt.IngoId != null)
                    {
                        if (pt.IngoName != null && pt.IngoName.Contains("HOLLAND"))
                            pt.IngoName = "162862";
                        else if (pt.IngoName != null && pt.IngoName.Contains("Union"))
                            pt.IngoName = "162851";
                        else if (pt.IngoName != null && pt.IngoName.Contains("MDM"))
                            pt.IngoName = "162859";
                        else if (pt.IngoName != null && pt.IngoName.Contains("PGK"))
                            pt.IngoName = "162863";
                        else if (pt.IngoName != null && pt.IngoName.Contains("PSI"))
                            pt.IngoName = "162865";
                        else if (pt.IngoName == null)
                            pt.IngoName = "5622";

                        db.InsertOrReplace(pt);
                    }
                }
            });
            MessageBox.Show("Fix is done!", "Data Fix");
        }

        private void btnDalaFix_Click(object sender, RoutedEventArgs e)
        {
            var db = LocalDb.Instance.db;
            var allVisits = db.Table<VisitModel>();
            db.RunInTransaction(() =>
            {
                foreach(var v in allVisits)
                {
                    if (v.ArtDrugCombined == null)
                        v.ArtDrugCombined = "";
                    if (v.ArtDosageCombined == null)
                        v.ArtDosageCombined = "";

                    db.InsertOrReplace(v);
                }
            });
            MessageBox.Show("Fix is done!", "Data Fix");
        }

        private void btnLfuFix_Click(object sender, RoutedEventArgs e)
        {
            this.Dispatcher.Invoke(new Action(delegate ()
            {
                this.pbar.Visibility = Visibility.Visible;
            }));

            var db = LocalDb.Instance.db;
            var allPatients = db.Table<PatientModel>();
            var allVisits = db.Table<VisitModel>();
            db.Table<OutcomeModel>().Where(x=> x.OutcomeType == GlobalVars.EOF_LFU).ToList().ForEach(x => { db.Delete(x); });
            var allOutcomes = db.Table<OutcomeModel>();
            var ptReportingOutcomeNull = allOutcomes.Where(x => x.OutcomeReportDt == null).ToList();
            foreach(var outcome in ptReportingOutcomeNull)
            {
                outcome.OutcomeReportDt = outcome.OutcomeDt;
                db.InsertOrReplace(outcome);
            }

            var ptOutcomeNull = allOutcomes.Where(x => x.OutcomeDt == null).ToList();
            foreach (var outcome in ptOutcomeNull)
            {
                outcome.OutcomeDt = outcome.OutcomeReportDt;
                db.InsertOrReplace(outcome);
            }
            Task.Run(() =>
            { 
                db.RunInTransaction(() =>
                {
                    List<VisitModel> visitList;
                    List<OutcomeModel> ptOutcome;
                    allOutcomes = db.Table<OutcomeModel>();

                    foreach (var pt in allPatients)
                    {
                        visitList = new List<VisitModel>();
                        ptOutcome = allOutcomes.Where(x => x.PatientId == pt.PatientId).OrderBy(x => x.OutcomeDt).ToList();
                        visitList = allVisits.Where(x => x.PatientId == pt.PatientId).OrderBy(x => x.VisitDt).ToList();
                        if(visitList.Count > 0)
                        {
                            var lastVisit = visitList.Last();
                            OutcomeModel latestStatus = null;

                            int loop = visitList.Count - 1;

                            if (loop > 1)
                                for (var i = 0; i < loop; i++)
                                {
                                    foreach (var artOut in ptOutcome)
                                    {
                                        db.InsertOrReplace(artOut);

                                        if (artOut.OutcomeDt.Value.Date < visitList[i].VisitDt.Date)
                                        {
                                            latestStatus = artOut;
                                            pt.CurrentStatus = latestStatus.OutcomeType;
                                            break;
                                        }
                                    }

                                    var lfu = visitList[i].NextVisitDt.AddDays(GlobalVars.LFU_COUNT);
                                    if (visitList[i + 1].VisitDt >= lfu)
                                    {
                                        if ((latestStatus == null
                                        || (latestStatus != null && latestStatus.OutcomeDt > lfu))
                                            )
                                        {
                                            var lfuNew = new OutcomeModel
                                            {
                                                PatientId = pt.PatientId.Value,
                                                OutcomeType = GlobalVars.EOF_LFU,
                                                OutcomeDt = lfu,
                                                OutcomeReportDt = lfu
                                            };
                                            db.Insert(lfuNew);
                                            pt.CurrentStatus = GlobalVars.STATUS_LFU;
                                        }
                                    }
                                }

                            if (latestStatus != null && lastVisit.VisitDt >= latestStatus.OutcomeDt)
                            {
                                pt.CurrentStatus = latestStatus.OutcomeType;
                            }
                            else
                            {
                                var today = DateTime.Today;
                                if (lastVisit.NextVisitDt >= today)
                                    pt.CurrentStatus = GlobalVars.STATUS_REGULAR;
                                else if (lastVisit.NextVisitDt.AddDays(GlobalVars.LFU_COUNT) > today)
                                    pt.CurrentStatus = GlobalVars.STATUS_MISSING;
                                else
                                {
                                    pt.CurrentStatus = GlobalVars.STATUS_UNKNOWN;
                                }
                            }
                            db.InsertOrReplace(pt);
                        }
                    }
                
                });
                this.Dispatcher.Invoke(new Action(delegate ()
                {
                    this.pbar.Visibility = Visibility.Hidden;
                }));
                MessageBox.Show("Fix is done!", "Data Fix");
            });
        }

        private void btnIptFix_Click(object sender, RoutedEventArgs e)
        {
            this.Dispatcher.Invoke(new Action(delegate ()
            {
                this.pbar.Visibility = Visibility.Visible;
            }));

            var db = LocalDb.Instance.db;            
            Task.Run(() =>
            {
                db.RunInTransaction(() =>
                {
                    var allVisits = db.Table<VisitModel>().Where(x => x.IPTDecision == true && x.IPT == false).ToList();
                    //Debug.WriteLine("allVisits.Count: " + allVisits.Count);
                    foreach (var visit in allVisits)
                    {
                        visit.IPT = true;
                        db.InsertOrReplace(visit);
                    }
                });
                this.Dispatcher.Invoke(new Action(delegate ()
                {
                    this.pbar.Visibility = Visibility.Hidden;
                }));
                MessageBox.Show("Fix is done!", "Data Fix");
            });
        }

        private void btnBC_Click(object sender, RoutedEventArgs e)
        {
            var db = LocalDb.Instance.db;
            var startDt = new DateTime(2020, 1, 1);
            var endDt = new DateTime(2021, 1, 1);
            var visits = db.Table<VisitModel>().Where(x => x.VisitDt >= startDt && x.VisitDt <= endDt).ToList();
            int BNeg = 0;
            int BPos = 0;
            int CNeg = 0;
            int CPos = 0;
            foreach (var v in visits)
            {
                if (v.HBV.HasValue)
                {
                    if (v.HBV.Value)
                        BPos++;
                    else
                        BNeg++;
                }
                if (v.HCV.HasValue)
                {
                    if (v.HCV.Value)
                        CPos++;
                    else
                        CNeg++;
                }
            }

            System.Diagnostics.Debug.WriteLine($"HBV(+) : {BPos} | HBV(-) : {BNeg}");
            System.Diagnostics.Debug.WriteLine($"HCV(+) : {CPos} | HCV(-) : {CNeg}");
        }

        private void btnUnionFix_Click(object sender, RoutedEventArgs e)
        {
            var db = LocalDb.Instance.db;
            db.RunInTransaction(() =>
            {
                var allPatients = db.Table<PatientModel>().ToList();
                var allOutcomes = db.Table<OutcomeModel>().ToList();

                foreach(var pt in allPatients)
                {
                    var outcomes = allOutcomes.Where(x => x.PatientId == pt.PatientId).OrderBy(x => x.OutcomeDt).ToList();
                    var newClinic = string.Empty;
                    foreach (var oh in outcomes)
                    {
                        if (oh.OutcomeType == GlobalVars.EOF_TransferOut)
                            newClinic = oh.NewClinic;
                    }
                    pt.NewClinic = newClinic;
                    db.InsertOrReplace(pt);
                }
            });

            MessageBox.Show("Transfer fix is done.", "Transfer Fix");
        }

        private void btnRiskFxFix_Click(object sender, RoutedEventArgs e)
        {
            var db = LocalDb.Instance.db;
            db.RunInTransaction(() =>
            {
                var allPatients = db.Table<PatientModel>().ToList();
                
                foreach (var pt in allPatients)
                {
                    if (!GlobalVars.RiskFactorDict.ContainsKey(pt.RiskFactor))
                        pt.RiskFactor = 1 << 4; // Others

                    if (!GlobalVars.RiskFactorDict.ContainsKey(pt.RiskFactor2))
                        pt.RiskFactor2 = 1 << 4; // Others
                    db.InsertOrReplace(pt);
                }
            });

            MessageBox.Show("Risk factor fix is done.", "Risk Factor Fix");
        }

        private void btnPsiImport_Click(object sender, RoutedEventArgs e)
        {
            this.Dispatcher.Invoke(new Action(delegate ()
            {
                this.pbar.Visibility = Visibility.Visible;
            }));

            var dialog = new OpenFileDialog();
            var siteName = comboReportSite.SelectedValue == null ? "" : comboReportSite.SelectedValue.ToString();
            dialog.InitialDirectory = Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.Desktop));
            dialog.DefaultExt = ".xlsx";
            dialog.Filter = "Microsoft Excel Files|*.xlsx|All Files|*.*";
            dialog.Multiselect = false;

            if (dialog.ShowDialog() == true)
            {
                Task.Run(() =>
                {
                    ImportPsiData.Import(this,dialog.FileName, siteName);
                    this.Dispatcher.Invoke(new Action(delegate ()
                    {
                        this.pbar.Visibility = Visibility.Hidden;
                    }));
                    MessageBox.Show("PSI Import is done.", "PSI Import");
                });
            }
        }

        private void btnViralLoadImport_Click(object sender, RoutedEventArgs e)
        {
            try
            {

                var dialog = new OpenFileDialog();
                var siteName = comboReportSite.SelectedValue == null ? "" : comboReportSite.SelectedValue.ToString();
                dialog.InitialDirectory = Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.Desktop));
                dialog.DefaultExt = ".xlsx";
                dialog.Filter = "Microsoft Excel Files|*.xlsx|All Files|*.*";
                dialog.Multiselect = false;

                if (dialog.ShowDialog() == true)
                {
                    pbar.Visibility = Visibility.Visible;
                    btnVlImport.IsEnabled = false;
                    //ViralLoadImporter.Import(this, dialog.FileName, siteName);
                    var openmrs = new ViralLoadImporter(this);
                    openmrs.Import(this, dialog.FileName, siteName);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Viral Load Result Import Error");
            }
        }

        private void btnLegacyFix_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog();
            dialog.InitialDirectory = Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.Desktop));
            dialog.DefaultExt = ".xlsx";
            dialog.Filter = "Legacy Excel Files|*.xlsx|All Files|*.*";
            dialog.Multiselect = false;

            if (dialog.ShowDialog() == true)
            {
                Task.Run(() =>
                {
                    var legacy = new LegacyFixer(dialog.FileName);
                    legacy.fix();
                });
            }

        }

        private void btnFixedOpenMRSId_Click(object sender, RoutedEventArgs e)
        {
            using (var od = new OpenMRSContext())
            {
                var patients = od.PatientIdentifiers.Where(x=> x.identifier_type==3).ToList();
                foreach(var pt in patients)
                {
                    pt.identifier = generateOpenMRSId(pt.patient_id);
                    od.Entry(pt).State = EntityState.Modified;
                }
                od.SaveChanges();
            }
            

            MessageBox.Show("OpenMRS ID fix is done.", "OpenMRS ID Fix");
        }
        string LuhnString = "34679ACDEFGHJKLMNPRTUVWXY";
        private string generateOpenMRSId(int personId)
        {
            string baseline = "M";
            int n = 25;
            List<int> points = new List<int>();
            Dictionary<int, string> ReadyOpenMRSIds = new Dictionary<int, string>();
            points.Clear();

            int baseP = personId;
            int lastPoint = baseP % n;
            int quotient = baseP / n;

            var secondPoint = 0;
            if (quotient < n)
                secondPoint = quotient;
            else
                secondPoint = quotient % n;
            while (quotient >= n)
            {
                quotient = quotient / n;
                points.Add(quotient);
            }
            points.Add(secondPoint);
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

        private void btnLegacyImport_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog();
            dialog.InitialDirectory = Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.Desktop));
            dialog.DefaultExt = ".xlsx";
            dialog.Filter = "Legacy Excel Files|*.xlsx|All Files|*.*";
            dialog.Multiselect = false;

            if (dialog.ShowDialog() == true)
            {
                Task.Run(() =>
                {
                    var legacy = new LegacyExcelImporter(dialog.FileName);
                    legacy.startImport();
                });
            }
        }
    }
}
