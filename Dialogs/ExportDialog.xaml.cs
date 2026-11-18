using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using OpenMRSLite.Helpers.NAP;
using OpenMRSLite.Helpers.Reports;
using OpenMRSLite.Helpers;
using OpenMRSLite.Helpers.OpenMRS;
using OpenMRSLite.Models.Local;
using OpenMRSLite.DAL;
using System.Linq;
using OpenMRSLite.Helpers.PSI;
using Google.Protobuf.WellKnownTypes;

namespace OpenMRSLite.Dialogs
{
    /// <summary>
    /// Interaction logic for ExportDialog.xaml
    /// </summary>
    public partial class ExportDialog : Window
    {
        public ExportDialog()
        {
            InitializeComponent();
            InitForm();
        }

        private void InitForm()
        {
            var currentYear = DateTime.Now.Year;

            pbar.Visibility = Visibility.Hidden;
            List<int> months = new List<int>();
            for (int i = 1; i <= 12; i++)
                months.Add(i);

            List<int> qrs = new List<int>();
            for (int i = 1; i <= 4; i++)
                qrs.Add(i);

            List<int> years = new List<int>();
            for (int y = 2000; y < 2050; y++)
                years.Add(y);

            comboMonthlyMonth.ItemsSource = months;
            comboMonthlyMonth.SelectedValue = DateTime.Now.Month;

            comboMonthlyYear.ItemsSource = years;
            comboMonthlyYear.SelectedValue = currentYear;

            comboNAPReportMonth.ItemsSource = months;
            comboNAPReportMonth.SelectedValue = DateTime.Now.Month;

            comboNAPReportYear.ItemsSource = years;
            comboNAPReportYear.SelectedValue = currentYear;

            dpAppointment.SelectedDate = DateTime.Now;
            dpAppointment.DisplayDate = DateTime.Now;
            dpAppointmentEnd.SelectedDate = DateTime.Now;
            dpAppointmentEnd.DisplayDate = DateTime.Now;

            dpAppForecast.SelectedDate = DateTime.Now;
            dpAppForecast.DisplayDate = DateTime.Now;

            comboHivTBReportQr.ItemsSource = qrs;
            comboHivTBReportQr.SelectedValue = 1;

            comboHivTBReportYear.ItemsSource = years;
            comboHivTBReportYear.SelectedValue = currentYear;

            comboCohortReportYear.ItemsSource = years;
            comboCohortReportYear.SelectedValue= currentYear;           

            dpRawHepCFromDate.SelectedDate = DateTime.Now;
            dpRawHepCFromDate.DisplayDate = DateTime.Now;

            dpRawHepCToDate.SelectedDate = DateTime.Now;
            dpRawHepCToDate.DisplayDate = DateTime.Now;

            dpHepCToDate.SelectedDate = DateTime.Now;
            dpHepCToDate.DisplayDate = DateTime.Now;

            dpHepCFromDate.SelectedDate = DateTime.Now;
            dpHepCFromDate.DisplayDate = DateTime.Now;

            dpVlFromDate.SelectedDate = DateTime.Now;
            dpVlFromDate.DisplayDate = DateTime.Now;

            dpVlToDate.SelectedDate = DateTime.Now;
            dpVlToDate.DisplayDate = DateTime.Now;

            comboOiYear.ItemsSource = years;
            comboOiYear.SelectedValue = currentYear;

            dpEwiFromDate.SelectedDate = new DateTime(currentYear, 1, 1);
            dpEwiFromDate.DisplayDate = dpEwiFromDate.SelectedDate.Value;

            dpEwiToDate.SelectedDate = new DateTime(currentYear, 12, 31);
            dpEwiToDate.DisplayDate = dpEwiToDate.SelectedDate.Value;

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

        private void btnBackupDB_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog();
            dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            dialog.FileName = string.Format("OpenMRSLite_backup_{0}",DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            dialog.DefaultExt = ".db3";
            dialog.Filter = "OpenMRS Lite Data Files|*.db3";

            if (dialog.ShowDialog() == true)
            {
                var fileName = dialog.FileName;
                var siteName = comboReportSite.SelectedValue == null ? "" : comboReportSite.SelectedValue.ToString();
                var sqliteDb = new LocalDb(fileName);
                var db = sqliteDb.db;
                var source = LocalDb.Instance.db;
                db.RunInTransaction(() =>
                {
                    var configs = source.Table<ConfigurationModel>().Where(x => x.ConfigName != GlobalVars.DBID);
                    foreach (var cf in configs)
                        db.Insert(cf);

                    var allPatients = source.Table<PatientModel>().ToList();
                    
                    if (!string.IsNullOrEmpty(siteName))
                        allPatients = allPatients.Where(x => x.SiteName == siteName).ToList();
                    foreach(var opt in allPatients)
                    {
                        var oldID = opt.PatientId;
                        opt.PatientId = null;
                        db.Insert(opt);
                        int pid = opt.PatientId.Value;

                        // Outcomes
                        var outcomes = source.Table<OutcomeModel>().Where(x => x.PatientId == oldID);
                        foreach (var outcome in outcomes)
                        {
                            outcome.PatientId = pid;
                            db.Insert(outcome);
                        }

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

                        // HepC History
                        var hepC = source.Table<HepCModel>().Where(x => x.PatientId == oldID);
                        foreach (var hep in hepC)
                        {
                            hep.PatientId = pid;
                            db.Insert(hep);
                        }

                        // Lab History
                        var lab = source.Table<LabHistoryModel>().Where(x => x.PatientId == oldID);
                        foreach (var l in lab)
                        {
                            l.PatientId = pid;
                            db.Insert(l);
                        }

                        // Visits
                        var visits = source.Table<VisitModel>().Where(x => x.PatientId == oldID);
                        foreach (var v in visits)
                        {
                            v.PatientId = pid;
                            db.Insert(v);
                        }
                    }
                });
                db.Close();

                MessageBox.Show("Database backup process is finished.", "Data Backup");
            }
        }

        private void btnLegacyExcel_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog();
            dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            dialog.FileName = string.Format("LegacyExcel_{0}", DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            dialog.DefaultExt = ".xlsm";
            dialog.Filter = "Macro-Enabled Workbook|*.xlsm";

            if (dialog.ShowDialog() == true)
            {
                var fileName = dialog.FileName;
                var siteName = comboReportSite.SelectedValue == null ? "" : comboReportSite.SelectedValue.ToString();
                var legacy = new LegacyExcelWriter(fileName, siteName);
                if (legacy.save())
                {
                    MessageBox.Show("Legacy Macro Excel is successfully saved!", "Macro Excel Export");
                }
                else
                {
                    MessageBox.Show("There are some problem in exporting excel file. Please check Data Complete Column.", "Export Error");
                }
            }
        }

        private void btnExportStdExcel_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("This function is not implemented yet!", "Export Error");
        }

        private void btnMonthlyExcel_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new SaveFileDialog();
                dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                dialog.FileName = string.Format("Monthly_Excel_{0}", DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                dialog.DefaultExt = ".xlsx";
                dialog.Filter = "Excel Workbook|*.xlsx";
                int month = 1;
                int year = 2020;

                if (dialog.ShowDialog() == true &&
                    int.TryParse(comboMonthlyMonth.SelectedValue.ToString(), out month) &&
                    int.TryParse(comboMonthlyYear.SelectedValue.ToString(), out year))
                {
                    var fileName = dialog.FileName;
                    var siteName = comboReportSite.SelectedValue == null ? "" : comboReportSite.SelectedValue.ToString();

                    Task.Run(() =>
                    {
                        var legacy = new MonthlyExcelExporter(fileName, month, year, siteName);
                        if (legacy.save())
                        {
                            MessageBox.Show("Monthly Excel is successfully saved!", "Monthly Excel Export");
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Export Error");
            }
        }

        private void btnAppointmentList_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new SaveFileDialog();
                var dt = dpAppointment.SelectedDate.Value;
                var endDt = dpAppointmentEnd.SelectedDate.HasValue? dpAppointmentEnd.SelectedDate.Value : dpAppointment.SelectedDate.Value;
                dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                dialog.FileName = string.Format("Appointment_{0}", dt.ToString("dd-MMM-yyyy"));
                if(dt != endDt) dialog.FileName = string.Format("Appointment_{0}-{1}", dt.ToString("dd-MMM-yyyy"), endDt.ToString("dd-MMM-yyyy"));
                dialog.DefaultExt = ".xlsx";
                dialog.Filter = "Excel Workbook|*.xlsx";


                if (dialog.ShowDialog() == true && dpAppointment.SelectedDate.HasValue)
                {
                    var fileName = dialog.FileName;
                    var siteName = comboReportSite.SelectedValue == null ? "" : comboReportSite.SelectedValue.ToString();

                    Task.Run(() =>
                    {
                        var appoint = new AppointmentExporter(fileName, dt, endDt, siteName);
                        if (appoint.save())
                        {
                            MessageBox.Show("Appointment Excel is successfully saved!", "Appointment Excel Export");
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Export Error");
            }
        }
        
        private void btnForcestAppList_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new SaveFileDialog();
                var dt = dpAppForecast.SelectedDate.Value;
                dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                dialog.FileName = string.Format("Appointment List (For Forecast)_{0}", dt.ToString("dd -MMM-yyyy"));
                dialog.DefaultExt = ".xlsx";
                dialog.Filter = "Excel Workbook|*.xlsx";


                if (dialog.ShowDialog() == true && dpAppForecast.SelectedDate.HasValue)
                {
                    var fileName = dialog.FileName;
                    var siteName = comboReportSite.SelectedValue == null ? "" : comboReportSite.SelectedValue.ToString();

                    Task.Run(() =>
                    {
                        var appoint = new AppForForecastExporter(fileName, dt, siteName);
                        appoint.GenerateReport();
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Forecasting Appointment List Error");
            }
        }
        
        private void btnMonthlyReport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new SaveFileDialog();
                dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                dialog.FileName = string.Format("NAP_Monthly_{0}", DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                dialog.DefaultExt = ".xlsx";
                dialog.Filter = "Excel Workbook|*.xlsx";
                int month = 1;
                int year = 2020;

                if (dialog.ShowDialog() == true &&
                    int.TryParse(comboNAPReportMonth.SelectedValue.ToString(), out month) &&
                    int.TryParse(comboNAPReportYear.SelectedValue.ToString(), out year))
                {
                    var fileName = dialog.FileName;
                    var siteName = comboReportSite.SelectedValue == null ? "" : comboReportSite.SelectedValue.ToString();

                    Task.Run(() =>
                    {
                        var report = new NAPMonthlyReport(fileName, month, year, siteName);
                        report.generateReport();
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Monthly Report Error");
            }
        }

        private void btnExportOpenMRS_Click(object sender, RoutedEventArgs e)
        {
            pbar.Visibility = Visibility.Visible;
            btnExportOpenMRS.IsEnabled = false;
            var openmrs = new OpenMRSImporter(this);
            openmrs.ImportFromLocalStorage();
        }
        
        private void btnExportOpenMRSVisit_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog();
            dialog.InitialDirectory = Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.Desktop));
            dialog.DefaultExt = ".db3";
            dialog.Filter = "OpenMRS Lite Data Files|*.db3|All Files|*.*";
            dialog.Multiselect = false;

            if (dialog.ShowDialog() == true)
            {
                Task.Run(() =>
                {
                    var openmrs = new OpenMRSImporter(this);
                    openmrs.ImportVisitsOnly(dialog.FileName);
                });
            }
        }

        private void btnHivTbReport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new SaveFileDialog();
                dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                dialog.FileName = string.Format("HIV_TB_{0}", DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                dialog.DefaultExt = ".xlsx";
                dialog.Filter = "Excel Workbook|*.xlsx";
                int qr = 1;
                int year = 2020;

                if (dialog.ShowDialog() == true &&
                    int.TryParse(comboHivTBReportQr.SelectedValue.ToString(), out qr) &&
                    int.TryParse(comboHivTBReportYear.SelectedValue.ToString(), out year))
                {
                    var fileName = dialog.FileName;
                    var siteName = comboReportSite.SelectedValue == null ? "" : comboReportSite.SelectedValue.ToString();

                    Task.Run(() =>
                    {
                        var report = new HivTbReport(fileName, qr, year, siteName);
                        report.generateReport();
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "TB HIV Report Error");
            }
        }

        private void btnCohortReport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new SaveFileDialog();
                dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                dialog.FileName = string.Format("Cohort_{0}", DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                dialog.DefaultExt = ".xlsx";
                dialog.Filter = "Excel Workbook|*.xlsx";
                int year = 2020;

                if (dialog.ShowDialog() == true &&
                    int.TryParse(comboCohortReportYear.SelectedValue.ToString(), out year))
                {
                    var fileName = dialog.FileName;
                    var siteName = comboReportSite.SelectedValue == null ? "" : comboReportSite.SelectedValue.ToString();

                    Task.Run(() =>
                    {
                        var report = new CohortReport(fileName, year, siteName);
                        report.generateReport();
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Cohort Report Error");
            }
        }

        private void btnHepCReport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var checkValue = rdCo.IsChecked == true
                    ? "co"
                    : rdMono.IsChecked == true
                        ? "mono"
                        : "both";

                var dialog = new SaveFileDialog();
                var df = dpHepCFromDate.SelectedDate.Value;
                var dt = dpHepCToDate.SelectedDate.Value;

                dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                dialog.FileName = string.Format("NHCP_Report_{0}", DateTime.Now.ToString("yyyyMMdd_HHmmss"));               
                dialog.DefaultExt = ".xlsx";
                dialog.Filter = "Excel Workbook|*.xlsx";                
               
                if (dialog.ShowDialog() == true && dpHepCFromDate.SelectedDate.HasValue && dpHepCToDate.SelectedDate.HasValue)
                {
                    var fileName = dialog.FileName;
                    var siteName = comboReportSite.SelectedValue == null ? "" : comboReportSite.SelectedValue.ToString();

                    Task.Run(() =>
                    {
                        var report = new HepCMonthlyReport(fileName, df, dt, siteName, checkValue);
                        report.generateReport();                     

                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "NHCP Report Error");
            }
        }

        private void btnExportHepCReport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new SaveFileDialog();
                var df = dpRawHepCFromDate.SelectedDate.Value;
                var dt= dpRawHepCToDate.SelectedDate.Value;
                dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                dialog.FileName = string.Format("RawData_HepC_{0}", DateTime.Now.ToString("yyyyMMdd_HHmmss"));               
                dialog.DefaultExt = ".xlsx";
                dialog.Filter = "Excel Workbook|*.xlsx";
               
                if (dialog.ShowDialog() == true && dpRawHepCFromDate.SelectedDate.HasValue && dpRawHepCToDate.SelectedDate.HasValue)
                    {
                    var fileName = dialog.FileName;
                    var siteName = comboReportSite.SelectedValue == null ? "" : comboReportSite.SelectedValue.ToString();

                    Task.Run(() =>
                    {
                        var appoint = new HepCRawExporter(fileName, df,dt, siteName);
                        if (appoint.save())
                        {
                            MessageBox.Show("Raw Data for HepC Excel is successfully saved!", "HepC Raw Data Excel Export");
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Export Error");
            }
        }

        private void btnEwiReport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new SaveFileDialog();
                dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                dialog.FileName = string.Format("EWI_Yearly_{0}", DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                dialog.DefaultExt = ".xlsx";
                dialog.Filter = "Excel Workbook|*.xlsx";

                if (dialog.ShowDialog() == true && dpEwiFromDate.SelectedDate.HasValue && dpEwiToDate.SelectedDate.HasValue)
                {
                    var fileName = dialog.FileName;
                    var siteName = comboReportSite.SelectedValue == null ? "" : comboReportSite.SelectedValue.ToString();
                    var from = dpEwiFromDate.SelectedDate.Value;
                    var to = dpEwiToDate.SelectedDate.Value;
                    Task.Run(() =>
                    {
                        var report = new EWIReport(fileName, from, to, siteName);
                        report.generateReport();
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "EWI Report");
            }
        }

        private void btnSelectedExport_Click(object sender, RoutedEventArgs e)
        {
            var exportWindow = new PatientTransferDialog();
            exportWindow.Show();
            this.Close();
        }

        private void btnPsiExport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new SaveFileDialog();
                dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                dialog.FileName = string.Format("PsiExcelExport_{0}", DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                dialog.DefaultExt = ".xlsx";
                dialog.Filter = "Macro-Enabled Workbook|*.xlsx";

                if (dialog.ShowDialog() == true)
                {
                    var fileName = dialog.FileName;
                    var siteName = comboReportSite.SelectedValue == null ? "" : comboReportSite.SelectedValue.ToString();

                    Task.Run(() =>
                    {
                        var legacy = new PsiExcelWriter(fileName, siteName);
                        legacy.GenerateExport();
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "PSI Report Error");
            }

        }

        private void btnVlReport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var checkValue = rdTestedDt.IsChecked == true ? "test": "result";
                var dialog = new SaveFileDialog();
                var startDt = dpVlFromDate.SelectedDate.Value;
                var endDt = dpVlToDate.SelectedDate.HasValue ? dpVlToDate.SelectedDate.Value : dpVlFromDate.SelectedDate.Value;
                dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                dialog.FileName = string.Format("ViralLoad_{0}", startDt.ToString("dd-MMM-yyyy"));
                if (startDt != endDt) dialog.FileName = string.Format("ViralLoad_{0}-{1}", startDt.ToString("dd-MMM-yyyy"), endDt.ToString("dd-MMM-yyyy"));
                dialog.DefaultExt = ".xlsx";
                dialog.Filter = "Excel Workbook|*.xlsx";


                if (dialog.ShowDialog() == true && dpAppointment.SelectedDate.HasValue)
                {
                    var fileName = dialog.FileName;
                    var siteName = comboReportSite.SelectedValue == null ? "" : comboReportSite.SelectedValue.ToString();

                    Task.Run(() =>
                    {
                        var appoint = new ViralLoadExporter(fileName, startDt, endDt, siteName, checkValue);
                        if (appoint.save())
                        {
                            MessageBox.Show("Viral Load Excel is successfully saved!", "Viral Load Excel Export");
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Viral Load Excel Export Error");
            }
        }

        private void btnExportOI_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new SaveFileDialog();
                dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                dialog.FileName = string.Format("OI_Export_{0}", DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                dialog.DefaultExt = ".xlsx";
                dialog.Filter = "Excel Workbook|*.xlsx";
                int year = 2020;

                if (dialog.ShowDialog() == true &&
                    int.TryParse(comboOiYear.SelectedValue.ToString(), out year))
                {
                    var fileName = dialog.FileName;
                    var siteName = comboReportSite.SelectedValue == null ? "" : comboReportSite.SelectedValue.ToString();

                    Task.Run(() =>
                    {
                        var oi = new OIExporter(fileName, year, siteName);
                        if (oi.save())
                        {
                            MessageBox.Show("OI List Export Excel is successfully saved!", "OI Excel Export");
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Export Error");
            }
        }

    }
}
