using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using OpenMRSLite.DAL;
using OpenMRSLite.Models.Local;
using OpenMRSLite.Helpers.Reports;
namespace OpenMRSLite.Views.Reports
{
 public partial class MissedAppointmentView : UserControl
 {
  private const int MissedPageSize = 10;
  private List<MissedAppointmentRow> missedAppointmentRows = new List<MissedAppointmentRow>(); private int missedPageIndex; private DateTime missedAppointmentsAsOf;
  public event EventHandler<ReportPatientEventArgs> PatientRequested;
  public static readonly DependencyProperty SiteNameProperty = DependencyProperty.Register(
   "SiteName", typeof(string), typeof(MissedAppointmentView), new PropertyMetadata(string.Empty));
  public string SiteName { get { return (string)GetValue(SiteNameProperty); } set { SetValue(SiteNameProperty, value); } }
  public MissedAppointmentView() { InitializeComponent(); }
  public void RefreshReport() { RefreshMissedAppointments(); }
  private void Patient_Click(object sender, RoutedEventArgs e)
  {
   var row = (sender as FrameworkElement)?.DataContext as MissedAppointmentRow;
   if (row == null || row.PatientId <= 0) return;
   e.Handled = true;
   PatientRequested?.Invoke(this, new ReportPatientEventArgs(row.PatientId, false));
  }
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
                    SiteName);
                missedAppointmentsAsOf = today;
                missedAppointmentRows = rows;
                missedPageIndex = 0;
                UpdateMissedAppointmentPage();
                txtMissedCutoff.Text = MissedAppointmentReport.FormatDate(today.AddDays(-MissedAppointmentReport.MissingDays));
                txtMissedWindow.Text = MissedAppointmentReport.FormatDate(today.AddDays(-MissedAppointmentReport.MissingDays)) +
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
                MessageBox.Show(Window.GetWindow(this), ex.Message, "Missed Appointment Follow-up",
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
            if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
            try
            {
                bool excel = dialog.FilterIndex == 2;
                var fileName = Path.ChangeExtension(dialog.FileName, excel ? ".xlsx" : ".csv");
                ReportViewExporter.Export(fileName, dgMissedAppointments, missedAppointmentRows,
                    $"Missed_Appointment_{exportedAt:ddMMyy}", excel);
                MessageBox.Show(Window.GetWindow(this), "Missing appointment list exported successfully.", "Export Report");
            }
            catch (Exception ex)
            {
                MessageBox.Show(Window.GetWindow(this), ex.Message, "Export Report", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }


 }
}
