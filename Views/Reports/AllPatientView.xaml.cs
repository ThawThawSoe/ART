using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using OpenMRSLite.DAL;
using OpenMRSLite.Helpers.Reports;
using OpenMRSLite.Models.Local;

namespace OpenMRSLite.Views.Reports
{
    public partial class AllPatientView : UserControl
    {
        private const int PageSize = 10;
        private List<AllPatientReportRow> rows = new List<AllPatientReportRow>();
        private int pageIndex;
        public event EventHandler<ReportPatientEventArgs> PatientRequested;
        public static readonly DependencyProperty SiteNameProperty = DependencyProperty.Register(
            "SiteName", typeof(string), typeof(AllPatientView), new PropertyMetadata(string.Empty));
        public string SiteName { get { return (string)GetValue(SiteNameProperty); } set { SetValue(SiteNameProperty, value); } }

        public AllPatientView() { InitializeComponent(); }
        public void RefreshReport()
        {
            try
            {
                var db = LocalDb.Instance.db;
                rows = AllPatientReport.BuildWithOutcomes(db.Table<PatientModel>().ToList(),
                    db.Table<VisitModel>().ToList(), db.Table<OutcomeModel>().ToList(), SiteName);
                pageIndex = 0;
                txtCount.Text = $"{rows.Count} patients as of {MissedAppointmentReport.FormatDate(DateTime.Today)}";
                UpdatePage();
            }
            catch (Exception ex)
            {
                rows.Clear();
                UpdatePage();
                txtCount.Text = "Unable to load the list. Please refresh.";
                MessageBox.Show(Window.GetWindow(this), ex.Message, "All Patient List", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        private void UpdatePage()
        {
            int pages = (rows.Count + PageSize - 1) / PageSize;
            pageIndex = Math.Max(0, Math.Min(pageIndex, pages - 1));
            dgPatients.ItemsSource = rows.Skip(pageIndex * PageSize).Take(PageSize).ToList();
            txtPage.Text = rows.Count == 0 ? "No patients" : $"Page {pageIndex + 1} of {pages} · " +
                $"{pageIndex * PageSize + 1}–{Math.Min((pageIndex + 1) * PageSize, rows.Count)} of {rows.Count}";
            btnPrevious.IsEnabled = pageIndex > 0;
            btnNext.IsEnabled = pageIndex + 1 < pages;
            btnExport.IsEnabled = rows.Count > 0;
        }
        private void Refresh_Click(object sender, RoutedEventArgs e) { RefreshReport(); }
        private void Previous_Click(object sender, RoutedEventArgs e) { pageIndex--; UpdatePage(); }
        private void Next_Click(object sender, RoutedEventArgs e) { pageIndex++; UpdatePage(); }
        private void Patient_Click(object sender, RoutedEventArgs e)
        {
            var row = (sender as FrameworkElement)?.DataContext as AllPatientReportRow;
            if (row == null || row.PatientId <= 0) return;
            e.Handled = true;
            PatientRequested?.Invoke(this, new ReportPatientEventArgs(row.PatientId, "AllPatients"));
        }
        private void Export_Click(object sender, RoutedEventArgs e)
        {
            var now = DateTime.Now;
            var dialog = new SaveFileDialog
            {
                FileName = $"All_Patient_List_{now:yyyyMMdd_HHmmss}",
                DefaultExt = ".csv", Filter = "CSV files|*.csv|Excel workbook|*.xlsx"
            };
            if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
            try
            {
                bool excel = dialog.FilterIndex == 2;
                ReportViewExporter.Export(Path.ChangeExtension(dialog.FileName, excel ? ".xlsx" : ".csv"),
                    dgPatients, rows, $"All_Patient_List_{now:ddMMyy}", excel);
                MessageBox.Show(Window.GetWindow(this), "All Patient List exported successfully.", "Export Report");
            }
            catch (Exception ex)
            {
                MessageBox.Show(Window.GetWindow(this), ex.Message, "Export Report", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
