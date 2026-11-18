using Microsoft.Win32;
using OpenMRSLite.DAL;
using OpenMRSLite.Helpers;
using OpenMRSLite.Models.Local;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace OpenMRSLite.Dialogs
{
    /// <summary>
    /// Interaction logic for PatientTransferDialog.xaml
    /// </summary>
    public partial class PatientTransferDialog : Window
    {
        public ObservableCollection<PatientModel> patients { get; set; } = new ObservableCollection<PatientModel>();
        public ObservableCollection<PatientModel> selectedPatients { get; set; } = new ObservableCollection<PatientModel>();
        public PatientTransferDialog()
        {
            InitializeComponent();
            loadData();
        }

        private void loadData()
        {
            var conn = LocalDb.Instance;
            patients = new ObservableCollection<PatientModel>(conn.db.Table<PatientModel>().ToList());
            DataContext = this;
        }

        private void btnMove_Click(object sender, RoutedEventArgs e)
        {
            var selections = dgPatients.SelectedItems.ToList();
            bool flag = false;
            foreach (PatientModel pt in selections)
            {
                if (pt.CurrentStatus != GlobalVars.STATUS_DEATH || pt.CurrentStatus != GlobalVars.STATUS_TOUT)
                {
                    selectedPatients.Add(pt);
                    patients.Remove(pt);
                }else { flag = true; }
            }

            if (flag)
            {
                MessageBox.Show("Can't choose patients with Transferred out & Death outcomes.", "Export Error");
            }
        }

        private void dgPatients_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            PatientModel pt = dgPatients.SelectedItem as PatientModel;
            if (pt.CurrentStatus != GlobalVars.STATUS_DEATH || pt.CurrentStatus != GlobalVars.STATUS_TOUT)
            {
                selectedPatients.Add(pt);
                patients.Remove(pt);
            }
            else
            {
                MessageBox.Show("Can't choose patients with Transferred out & Death outcomes.", "Export Error");
            }
        }

        private void dgSelectedPatients_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            PatientModel pt = dgSelectedPatients.SelectedItem as PatientModel;
            selectedPatients.Remove(pt);
            patients.Add(pt);
        }

        private void txtSiteName_KeyDown(object sender, KeyEventArgs e)
        {

        }

        private void btnExport_Click(object sender, RoutedEventArgs e)
        {
            if (selectedPatients.Count == 0)
                MessageBox.Show("There is no selected patient to export.", "Export Error");
            else if (txtSiteName.Text.Trim().Length == 0)
                MessageBox.Show("There is no transfer site name. Please enter site name.", "Export Error");
            else if (dpOutcomeDt.SelectedDate == null || !dpOutcomeDt.SelectedDate.HasValue)
                MessageBox.Show("There is no transfer date. Please enter transfer date.", "Export Error");
            else
            {
                var dialog = new SaveFileDialog();
                dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                dialog.FileName = string.Format("OpenMRSLite_export_{0}", DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                dialog.DefaultExt = ".db3";
                dialog.Filter = "OpenMRS Lite Data Files|*.db3";
                if (dialog.ShowDialog() == true)
                {
                    var fileName = dialog.FileName;
                    var siteName = txtSiteName.Text.Trim();
                    var outcomeDate = dpOutcomeDt.SelectedDate;
                    var db = LocalDb.Instance.db;

                    foreach(var pt in selectedPatients)
                    {
                        pt.CurrentStatus = GlobalVars.STATUS_TOUT;
                        var tout = new OutcomeModel
                        {
                            PatientId = pt.PatientId.Value,
                            OutcomeType = GlobalVars.EOF_TransferOut,
                            OutcomeReportDt = outcomeDate,
                            OutcomeDt = outcomeDate,
                            NewClinic = siteName
                        };
                        db.Insert(tout);
                        if(pt.CurrentArtRegimen != null && pt.CurrentArtRegimen != "")
                        {
                            pt.ArtBefore = true;
                            pt.ArtHistoryType = GlobalVars.EARLIER_LIFE_LONG_ART;
                        }
                        db.InsertOrReplace(pt);
                    }
                    ExportSelectedPatients(fileName, siteName, outcomeDate);
                }
            }
        }

        private void btnExit_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void ExportSelectedPatients(string fileName, string siteName, DateTime? date)
        {
            var sqliteDb = new LocalDb(fileName);
            var db = sqliteDb.db;
            var source = LocalDb.Instance.db;
            foreach (var opt in selectedPatients)
            {
                var oldID = opt.PatientId;
                opt.PatientId = null;
                opt.ArtBefore = true;
                opt.ArtHistoryType = GlobalVars.EARLIER_LIFE_LONG_ART;
                opt.EntryPoint = GlobalVars.TRANSFER_IN_ART;
                opt.NameOfPrevClinic = GlobalConst.SiteName;
                opt.TransferInDt = date;
                db.Insert(opt);
                int pid = opt.PatientId.Value;

                // Outcomes
                /*var outcomes = source.Table<OutcomeModel>().Where(x => x.PatientId == oldID);
                foreach (var outcome in outcomes)
                {
                    outcome.PatientId = pid;
                    db.Insert(outcome);
                }*/

                // ART History
                var histories = source.Table<ArtHistoryModel>().Where(x => x.PatientId == oldID);
                foreach (var hist in histories)
                {
                    hist.PatientId = pid;
                    db.Insert(hist);
                }

                // Family History
                var fams = source.Table<FamilyHistoryModel>().Where(x => x.PatientId == oldID);
                foreach (var fam in fams)
                {
                    fam.PatientId = pid;
                    db.Insert(fam);
                }

                // Visits
                var visits = source.Table<VisitModel>().Where(x => x.PatientId == oldID).OrderBy(x => x.VisitDt);
                var visitDrug = string.Empty;
                var artHistory = new ArtHistoryModel();
                artHistory.PatientId = pid;

                var lastVisit = new VisitModel();
                foreach (var v in visits)
                {
                    // first visit
                    if (string.IsNullOrEmpty(visitDrug))
                    {
                        artHistory.ArtStartDt = v.VisitDt;
                        artHistory.ArtDrug = v.ArtDrugCombined;
                        artHistory.ArtDosage = v.ArtDosageCombined;
                        artHistory.ArtPlace = 3;
                        artHistory.ArtLine = 1;
                        visitDrug = v.ArtDrugCombined;
                    }

                    // drug is changed
                    if (visitDrug != v.ArtDrugCombined)
                    {
                        artHistory.ArtEndDt = v.VisitDt;
                        db.Insert(artHistory);
                        artHistory.ArtHistoryId = null;
                        artHistory.ArtDrug = v.ArtDrugCombined;
                        artHistory.ArtDosage = v.ArtDosageCombined;
                        artHistory.ArtStartDt = v.VisitDt;
                        visitDrug = v.ArtDrugCombined;
                    }
                    lastVisit = v;
                }
                artHistory.ArtEndDt = date.Value.Date;
                db.Insert(artHistory);

                lastVisit.VisitID = null;
                lastVisit.PatientId = pid;
                lastVisit.VisitDt = date.Value;
                lastVisit.NextVisitDt = lastVisit.VisitDt.AddDays(GlobalVars.LFU_COUNT).Date;
                db.Insert(lastVisit);
            }

            MessageBox.Show("Database export process is finished.", "Data Export");
        }

        #region Noitfy Changes
        public event PropertyChangedEventHandler PropertyChanged;

        // This method is called by the Set accessor of each property.
        // The CallerMemberName attribute that is applied to the optional propertyName
        // parameter causes the property name of the caller to be substituted as an argument.
        private void NotifyPropertyChanged([CallerMemberName] String propertyName = "")
        {
            if (PropertyChanged != null)
            {
                PropertyChanged(this, new PropertyChangedEventArgs(propertyName));
            }
        }
        #endregion
    }
}
