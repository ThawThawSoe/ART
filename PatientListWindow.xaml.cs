using OpenMRSLite.DAL;
using OpenMRSLite.Models.Local;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using SQLiteNetExtensions.Extensions;
using OpenMRSLite.Helpers;
using Syncfusion.UI.Xaml.Grid;

namespace OpenMRSLite
{
    /// <summary>
    /// Interaction logic for PatientListWindow.xaml
    /// </summary>
    public partial class PatientListWindow : Window, INotifyPropertyChanged
    {
        public ObservableCollection<PatientModel> patients { get; set; } = new ObservableCollection<PatientModel>();
        public ObservableCollection<HepCModel> hepCpatients { get; set; } = new ObservableCollection<HepCModel>();
        private PatientModel selectedPatient;
        public PatientListWindow()
        {
            InitializeComponent();
            this.txtSearch.Focus();
            loadData();
        }

        private void loadData()
        {
            var conn = LocalDb.Instance;
            ApplyPatientFilter();
            hepCpatients = new ObservableCollection<HepCModel>(conn.db.Table<HepCModel>().ToList());
            DataContext = this;
            if (GlobalConst.MultipleSite)
            {
                var col = new GridTextColumn();
                col.MappingName = "SiteName";
                col.HeaderText = "Site Name";
                dgPatients.Columns.Add(col);
            }
        }
        private void txtSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                ApplyPatientFilter();
        }

        private void ShortTermFilter_Changed(object sender, RoutedEventArgs e)
        {
            ApplyPatientFilter();
        }

        private void ApplyPatientFilter()
        {
            var query = LocalDb.Instance.db.Table<PatientModel>();
            if (chkShortTermPatients.IsChecked == true)
                query = query.Where(patient => patient.is_shorterm_patient == true);

            var searchKey = txtSearch.Text.Trim().ToLower();
            if (searchKey.Length > 0)
            {
                query = query.Where(patient => patient.ArtId.ToLower().Contains(searchKey) ||
                    patient.BlackBookId.ToLower().Contains(searchKey) ||
                    patient.HepCTreatRegNo.ToLower().Contains(searchKey) ||
                    patient.Name.ToLower().Contains(searchKey) ||
                    patient.IngoId.ToLower().Contains(searchKey));
            }

            var matches = query.ToList();
            PopulateLatestVisitRegimens(LocalDb.Instance.db, matches);
            dgPatients.SelectedItem = null;
            selectedPatient = null;
            patients = new ObservableCollection<PatientModel>(matches);
            NotifyPropertyChanged(nameof(patients));
        }

        internal static void PopulateLatestVisitRegimens(SQLite.SQLiteConnection db,
            System.Collections.Generic.IEnumerable<PatientModel> patients)
        {
            var latestVisits = db.Query<VisitModel>(@"
                SELECT v.PatientId, v.ArtDrugCombined, v.ArtDosageCombined
                FROM Patients p
                INNER JOIN Visits v ON v.VisitID = (
                    SELECT latest.VisitID FROM Visits latest
                    WHERE latest.PatientId = p.PatientId
                    ORDER BY latest.VisitDt DESC, latest.VisitID DESC LIMIT 1)")
                .ToDictionary(v => v.PatientId);

            foreach (var patient in patients)
            {
                patient.LatestVisitRegimen = string.Empty;
                if (!patient.PatientId.HasValue ||
                    !latestVisits.TryGetValue(patient.PatientId.Value, out var visit)) continue;
                var drugs = (visit.ArtDrugCombined ?? string.Empty).Trim();
                var dosage = (visit.ArtDosageCombined ?? string.Empty).Trim();
                if (drugs.Length > 0)
                    patient.LatestVisitRegimen = dosage.Length > 0 ? $"{drugs} ({dosage})" : drugs;
            }
        }

        private void dgPatients_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            PatientModel pt = dgPatients.SelectedItem as PatientModel;
            if (pt == null)
                return;

            var wc = new WhiteCardWindow(pt);
            wc.Show();
            this.Close();
        }

        private void btnNew_Click(object sender, RoutedEventArgs e)
        {
            var wc = new WhiteCardWindow();
            wc.Show();
            this.Close();
        }

        private void btnShortTermPatient_Click(object sender, RoutedEventArgs e)
        {
            var registration = new WhiteCardWindow(isShortTerm: true);
            registration.Show();
            Close();
        }

        private void btnEdit_Click(object sender, RoutedEventArgs e)
        {
            PatientModel pt = dgPatients.SelectedItem as PatientModel;
            if (pt == null)
            {
                MessageBox.Show("Please select the patient to edit.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            var wc = new WhiteCardWindow(pt);
            wc.Show();
            this.Close();
        }

        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (selectedPatient != null)
            {
                if (MessageBox.Show("Are you sure that do you want to delete selected patient?", "Delete Patient",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes) 
                {
                    var pid = selectedPatient.PatientId;
                    var db = LocalDb.Instance.db;
                    db.RunInTransaction(() =>
                    {
                        var famHistIds = db.Table<FamilyHistoryModel>().Where(x => x.PatientId == pid);
                        db.DeleteAll(famHistIds);

                        var artHist = db.Table<ArtHistoryModel>().Where(x => x.PatientId == pid);                        
                        db.DeleteAll(artHist);

                        var outcomes = db.Table<OutcomeModel>().Where(x => x.PatientId == pid);
                        db.DeleteAll(outcomes);

                        var visits = db.Table<VisitModel>().Where(x => x.PatientId == pid);
                        db.DeleteAll(visits);

                        var hepC = db.Table<HepCModel>().Where(x => x.PatientId == pid);
                        db.DeleteAll(hepC);

                        db.Delete(selectedPatient);
                    });

                    patients.Remove(selectedPatient);
                    NotifyPropertyChanged("patients");
                }
            }
        }

        private void btnHome_Click(object sender, RoutedEventArgs e)
        {
            var main = new MainWindow(true);
            main.Show();
            this.Close();
        }

        private void dgPatients_SelectionChanged(object sender, Syncfusion.UI.Xaml.Grid.GridSelectionChangedEventArgs e)
        {
            selectedPatient = (PatientModel)dgPatients.SelectedItem;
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
