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
        /// <summary>True once patients were imported, so the caller can refresh the dashboard on close.</summary>
        public bool DataImported { get; private set; }
        private List<MissedAppointmentRow> missedAppointmentRows = new List<MissedAppointmentRow>();
        private DateTime missedAppointmentsAsOf;
        private const int MissedPageSize = 10;
        private int missedPageIndex;

        private void UpdateMissedAppointmentPage()
        {
            var count = missedAppointmentRows.Count;
            var pages = (count + MissedPageSize - 1) / MissedPageSize;
            missedPageIndex = Math.Max(0, Math.Min(missedPageIndex, pages - 1));
            dgMissedAppointments.ItemsSource = missedAppointmentRows
                .Skip(missedPageIndex * MissedPageSize).Take(MissedPageSize).ToList();
            txtMissedPage.Text = count == 0 ? "No patients" :
                $"Page {missedPageIndex + 1} of {pages} · " +
                $"{missedPageIndex * MissedPageSize + 1}–{Math.Min((missedPageIndex + 1) * MissedPageSize, count)} of {count}";
            btnMissedPrevious.IsEnabled = missedPageIndex > 0;
            btnMissedNext.IsEnabled = missedPageIndex + 1 < pages;
        }

        private void MissedPrevious_Click(object sender, RoutedEventArgs e)
        {
            missedPageIndex--;
            UpdateMissedAppointmentPage();
        }

        private void MissedNext_Click(object sender, RoutedEventArgs e)
        {
            missedPageIndex++;
            UpdateMissedAppointmentPage();
        }

        private void MissedAppointmentTab_Selected(object sender, RoutedEventArgs e)
        {
            if (ReferenceEquals(e.Source, missedAppointmentTab)) RefreshMissedAppointments();
        }

        private void RefreshMissedAppointments_Click(object sender, RoutedEventArgs e)
        {
            RefreshMissedAppointments();
        }

        private void RefreshMissedAppointments()
        {
            try
            {
                var today = DateTime.Today;
                var db = LocalDb.Instance.db;
                var rows = MissedAppointmentReport.Build(db.Table<PatientModel>().ToList(),
                    db.Table<VisitModel>().ToList(), db.Table<OutcomeModel>().ToList(), today,
                    Convert.ToString(comboReportSite.SelectedValue));
                missedAppointmentsAsOf = today;
                missedAppointmentRows = rows;
                missedPageIndex = 0;
                UpdateMissedAppointmentPage();
                txtMissedCutoff.Text = MissedAppointmentReport.FormatDate(today.AddDays(-MissedAppointmentReport.LfuDays));
                txtMissedWindow.Text = MissedAppointmentReport.FormatDate(today.AddDays(1 - MissedAppointmentReport.LfuDays)) +
                    " – " + MissedAppointmentReport.FormatDate(today.AddDays(-1));
                txtMissedCount.Text = $"{rows.Count} missing patients as of {MissedAppointmentReport.FormatDate(today)}";
                btnExportMissedCsv.IsEnabled = rows.Count > 0;
            }
            catch (Exception ex)
            {
                missedAppointmentRows.Clear();
                UpdateMissedAppointmentPage();
                btnExportMissedCsv.IsEnabled = false;
                txtMissedCount.Text = "Unable to load the follow-up list. Please refresh.";
                MessageBox.Show(this, ex.Message, "Missed Appointment Follow-up",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ExportMissedCsv_Click(object sender, RoutedEventArgs e)
        {
            var exportedAt = DateTime.Now;
            var dialog = new SaveFileDialog
            {
                FileName = MissedAppointmentReport.ExportFileName(exportedAt),
                DefaultExt = ".csv", Filter = "CSV files|*.csv|Excel workbook|*.xlsx"
            };
            if (dialog.ShowDialog(this) != true) return;
            try
            {
                bool excel = dialog.FilterIndex == 2;
                var fileName = Path.ChangeExtension(dialog.FileName, excel ? ".xlsx" : ".csv");
                MissedAppointmentReport.Export(fileName, missedAppointmentRows, exportedAt, excel);
                MessageBox.Show(this, "Missing appointment list exported successfully.", "Export Report");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Export Report", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void MissedPatient_Click(object sender, RoutedEventArgs e)
        {
            var link = sender as System.Windows.Documents.Hyperlink;
            var row = link?.DataContext as MissedAppointmentRow;
            if (row == null) return;
            var patient = LocalDb.Instance.db.Find<PatientModel>(row.PatientId);
            if (patient == null)
            {
                MessageBox.Show(this, "This patient record is no longer available.", "Patient Record");
                return;
            }
            new WhiteCardWindow(patient).Show();
            e.Handled = true;
        }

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
            dialog.FileName = string.Format("ReachCare_backup_{0}",DateTime.Now.ToString("yyyyMMdd_HHmmss"));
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

        private async void btnPreviewAppointmentList_Click(object sender, RoutedEventArgs e)
        {
            var start = dpAppointment.SelectedDate;
            var end = dpAppointmentEnd.SelectedDate ?? start;
            if (!start.HasValue || end < start)
            {
                MessageBox.Show(this, "Select a start date and an end date on or after it.", "Appointment Preview");
                return;
            }

            var exporter = new AppointmentExporter(null, start.Value, end.Value,
                Convert.ToString(comboReportSite.SelectedValue));
            await ShowReportPreviewAsync(btnPreviewAppointmentList,
                $"Next Appointment Patient List – {start:dd MMM yyyy} to {end:dd MMM yyyy}", () =>
                {
                    var patients = exporter.GetAppointments(out _, out var appointments);
                    return patients.Select(patient => new
                    {
                        patient.Name,
                        ARTNumber = patient.ArtId,
                        Site = patient.SiteName,
                        NextAppointment = appointments[patient.PatientId.Value].NextVisitDt.ToString("dd MMM yyyy")
                    }).ToList();
                });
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
        
        private async void btnPreviewMonthlyReport_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(Convert.ToString(comboNAPReportMonth.SelectedValue), out int month) ||
                !int.TryParse(Convert.ToString(comboNAPReportYear.SelectedValue), out int year))
            {
                MessageBox.Show(this, "Select a month and year first.", "NAP Monthly Report");
                return;
            }

            string siteName = Convert.ToString(comboReportSite.SelectedValue);
            btnPreviewMonthlyReport.IsEnabled = false;
            try
            {
                var report = new NAPMonthlyReport(null, month, year, siteName);
                var table = await Task.Run(report.GetReportTable);
                var rows = new[]
                {
                    new { Indicator = "Newly enrolled", Male = table.ptEnroll_M.Count, Female = table.ptEnroll_F.Count },
                    new { Indicator = "Waiting for ART", Male = table.ptWaiting_M.Count, Female = table.ptWaiting_F.Count },
                    new { Indicator = "On ART at start of month", Male = table.ptOnART_StartOfMonth_M.Count, Female = table.ptOnART_StartOfMonth_F.Count },
                    new { Indicator = "Started ART", Male = table.ptInitiate_ART_M.Count, Female = table.ptInitiate_ART_F.Count },
                    new { Indicator = "Transferred in", Male = table.ptTransferIn_M.Count, Female = table.ptTransferIn_F.Count },
                    new { Indicator = "Re-entered care", Male = table.ptReEntry_M.Count, Female = table.ptReEntry_F.Count }
                };
                var preview = new Window
                {
                    Owner = this,
                    Title = $"NAP Monthly Report Summary – {new DateTime(year, month, 1):MMMM yyyy}",
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Width = 560,
                    SizeToContent = SizeToContent.Height,
                    Content = new System.Windows.Controls.DataGrid
                    {
                        Margin = new Thickness(16),
                        ItemsSource = rows.Select(row => new { row.Indicator, row.Male, row.Female, Total = row.Male + row.Female }),
                        ColumnWidth = new System.Windows.Controls.DataGridLength(1, System.Windows.Controls.DataGridLengthUnitType.Star),
                        IsReadOnly = true,
                        CanUserAddRows = false
                    }
                };
                preview.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Monthly Report Preview Error");
            }
            finally
            {
                btnPreviewMonthlyReport.IsEnabled = true;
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

        /// <summary>
        /// Imports the legacy ART cohort workbook (Patients / Visits sheets).
        /// Every row is validated first against the confirmed mapping rules; if any
        /// row has an error nothing is imported and a review copy with the bad rows
        /// filled red is opened.
        /// </summary>
        private async void btnExportOpenMRS_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Choose the legacy ART cohort Excel file",
                Filter = "Excel files (*.xlsx)|*.xlsx"
            };
            if (dialog.ShowDialog(this) != true)
                return;

            pbar.Visibility = Visibility.Visible;
            btnExportOpenMRS.IsEnabled = false;
            try
            {
                var importer = new Helpers.Import.LegacyCohortImporter(dialog.FileName);
                var result = await Task.Run(() => importer.Validate());

                if (result.FatalError != null)
                {
                    MessageBox.Show(this, result.FatalError, "Import Patients", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (result.HasErrors)
                {
                    MessageBox.Show(this,
                        $"{result.ErrorRows} row(s) failed validation. Nothing was imported.\n\n" +
                        "The rows with errors are filled red in the review file, with the reason in the " +
                        "\"Import Validation\" column and sheet:\n" + result.ReviewFile +
                        "\n\nFix the red rows (in the review file or the original) and import that file again. " +
                        "Fixed rows lose their colour and drop out of the list.",
                        "Import Patients", MessageBoxButton.OK, MessageBoxImage.Warning);
                    OpenFile(result.ReviewFile);
                    return;
                }

                var warnings = result.ReviewCleaned
                    ? $"\n\nThe red marks and the \"Import Validation\" column/sheet were removed from {Path.GetFileName(result.ReviewFile)}."
                    : "";
                var answer = MessageBox.Show(this,
                    $"All rows passed validation.\n\nPatients: {result.PatientCount}\nVisits: {result.VisitCount}\n" +
                    $"Outcomes: {result.OutcomeCount}{warnings}\n\nImport into the database now?",
                    "Import Patients", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (answer != MessageBoxResult.Yes)
                    return;

                var imported = await Task.Run(() => importer.Import());
                if (imported > 0) DataImported = true;
                MessageBox.Show(this, $"{imported} patient(s) imported.", "Import Patients",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (IOException ex)
            {
                MessageBox.Show(this, "The review file could not be saved. Close it in Excel and try again.\n\n" + ex.Message,
                    "Import Patients", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Import failed. Nothing was imported.\n\n" + ex.Message,
                    "Import Patients", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                pbar.Visibility = Visibility.Hidden;
                btnExportOpenMRS.IsEnabled = true;
            }
        }

        /// <summary>
        /// Saves an empty import file in the format btnExportOpenMRS_Click reads:
        /// Patients sheet columns A-AR and Visits sheet columns A-K, headers in row 2.
        /// </summary>
        private void btnDownloadImportTemplate_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Title = "Save the import Excel template",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                FileName = "Patients_Import_Template",
                DefaultExt = ".xlsx",
                Filter = "Excel files (*.xlsx)|*.xlsx"
            };
            if (dialog.ShowDialog(this) != true)
                return;

            try
            {
                Helpers.Import.LegacyCohortImporter.WriteTemplate(dialog.FileName);
                if (MessageBox.Show(this,
                        "The import template was saved:\n" + dialog.FileName +
                        "\n\nFill the Patients sheet (columns A-AR) and the Visits sheet (columns A-K) from row 3, " +
                        "keeping the headers in row 2. Columns added after AR / K are ignored by the import.\n\nOpen it now?",
                        "Import Template", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
                    OpenFile(dialog.FileName);
            }
            catch (IOException ex)
            {
                MessageBox.Show(this, "The template could not be saved. If a file with that name is open in Excel, close it and try again.\n\n" + ex.Message,
                    "Import Template", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "The template could not be created.\n\n" + ex.Message,
                    "Import Template", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static void OpenFile(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                    System.Diagnostics.Process.Start(path);
            }
            catch { }
        }
        
        private async void btnPreviewHivTbReport_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(Convert.ToString(comboHivTBReportQr.SelectedValue), out int quarter) ||
                !int.TryParse(Convert.ToString(comboHivTBReportYear.SelectedValue), out int year))
            {
                MessageBox.Show(this, "Select a quarter and year first.", "TB-HIV Report");
                return;
            }

            var report = new HivTbReport(null, quarter, year, Convert.ToString(comboReportSite.SelectedValue));
            await ShowReportPreviewAsync(btnPreviewHivTbReport, $"TB-HIV Report Summary – Q{quarter} {year}", () =>
            {
                var table = report.getPatients();
                var rows = new[]
                {
                    new { Indicator = "People living with HIV", Male = table.PLHIV_QR_M_14.Count + table.PLHIV_QR_M_15.Count, Female = table.PLHIV_QR_F_14.Count + table.PLHIV_QR_F_15.Count },
                    new { Indicator = "Screened for TB", Male = table.TBScreen_QR_M_14.Count + table.TBScreen_QR_M_15.Count, Female = table.TBScreen_QR_F_14.Count + table.TBScreen_QR_F_15.Count },
                    new { Indicator = "Evaluated for TB", Male = table.TBEval_QR_M_14.Count + table.TBEval_QR_M_15.Count, Female = table.TBEval_QR_F_14.Count + table.TBEval_QR_F_15.Count },
                    new { Indicator = "Evaluated for TPT", Male = table.TptEval_QR_M_14.Count + table.TptEval_QR_M_15.Count, Female = table.TptEval_QR_F_14.Count + table.TptEval_QR_F_15.Count },
                    new { Indicator = "Eligible for TPT", Male = table.TptElig_QR_M_14.Count + table.TptElig_QR_M_15.Count, Female = table.TptElig_QR_F_14.Count + table.TptElig_QR_F_15.Count }
                };
                return rows.Select(row => new { row.Indicator, row.Male, row.Female, Total = row.Male + row.Female }).ToList();
            });
        }

        private async Task ShowReportPreviewAsync(System.Windows.Controls.Button button, string title,
            Func<System.Collections.IEnumerable> getRows)
        {
            button.IsEnabled = false;
            try
            {
                var rows = await Task.Run(getRows);
                if (!IsLoaded)
                    return;

                new Window
                {
                    Owner = this,
                    Title = title,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Width = 700,
                    Height = 400,
                    Content = new System.Windows.Controls.DataGrid
                    {
                        Margin = new Thickness(16),
                        ItemsSource = rows,
                        ColumnWidth = new System.Windows.Controls.DataGridLength(1, System.Windows.Controls.DataGridLengthUnitType.Star),
                        IsReadOnly = true,
                        CanUserAddRows = false
                    }
                }.ShowDialog();
            }
            catch (Exception ex)
            {
                if (IsLoaded)
                    MessageBox.Show(this, ex.Message, "Report Preview Error");
            }
            finally
            {
                button.IsEnabled = true;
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

        
        private void btnSelectedExport_Click(object sender, RoutedEventArgs e)
        {
            var exportWindow = new PatientTransferDialog();
            exportWindow.Show();
            this.Close();
        }

        #region cohortreport
        /*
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

        */
        #endregion

        #region HepCReport
        /*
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
        */

        #endregion

        #region ewi Report
        /*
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


        */

        #endregion

        #region psi report
        /*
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
        */

        #endregion

    }
}
