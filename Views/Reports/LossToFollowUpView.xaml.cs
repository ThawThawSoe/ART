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
 public partial class LossToFollowUpView : UserControl
 {
  private const int MissedPageSize = 10;
  private List<MissedAppointmentRow> lfuRows = new List<MissedAppointmentRow>(); private int lfuPageIndex;
  public event EventHandler<ReportPatientEventArgs> PatientRequested;
  public static readonly DependencyProperty SiteNameProperty = DependencyProperty.Register(
   "SiteName", typeof(string), typeof(LossToFollowUpView), new PropertyMetadata(string.Empty));
  public string SiteName { get { return (string)GetValue(SiteNameProperty); } set { SetValue(SiteNameProperty, value); } }
  public LossToFollowUpView() { InitializeComponent(); }
  public void RefreshReport() { RefreshLossToFollowUp(); }
  private void Patient_Click(object sender, RoutedEventArgs e)
  {
   var row = (sender as FrameworkElement)?.DataContext as MissedAppointmentRow;
   if (row == null || row.PatientId <= 0) return;
   e.Handled = true;
   PatientRequested?.Invoke(this, new ReportPatientEventArgs(row.PatientId, true));
  }
        private void RefreshLfu_Click(object sender, RoutedEventArgs e)
        {
            RefreshLossToFollowUp();
        }


        private void RefreshLossToFollowUp()
        {
            try
            {
                var today = DateTime.Today;
                var db = LocalDb.Instance.db;
                lfuRows = MissedAppointmentReport.BuildLossToFollowUp(
                    db.Table<PatientModel>().ToList(), db.Table<VisitModel>().ToList(),
                    db.Table<OutcomeModel>().ToList(), today, SiteName);
                lfuPageIndex = 0;
                txtLfuCount.Text = $"{lfuRows.Count} patients as of {MissedAppointmentReport.FormatDate(today)}";
                txtLfuCutoff.Text = "Next appointment on or before " +
                    MissedAppointmentReport.FormatDate(today.AddDays(-MissedAppointmentReport.LfuDays));
                UpdateLfuPage();
            }
            catch (Exception ex)
            {
                lfuRows.Clear();
                UpdateLfuPage();
                txtLfuCount.Text = "Unable to load the list. Please refresh.";
                MessageBox.Show(Window.GetWindow(this), ex.Message, "Loss to Follow Up List", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }


        private void UpdateLfuPage()
        {
            var count = lfuRows.Count;
            var pages = (count + MissedPageSize - 1) / MissedPageSize;
            lfuPageIndex = Math.Max(0, Math.Min(lfuPageIndex, pages - 1));
            dgLfuPatients.ItemsSource = lfuRows.Skip(lfuPageIndex * MissedPageSize).Take(MissedPageSize).ToList();
            txtLfuPage.Text = count == 0 ? "No patients" : $"Page {lfuPageIndex + 1} of {pages} · " +
                $"{lfuPageIndex * MissedPageSize + 1}–{Math.Min((lfuPageIndex + 1) * MissedPageSize, count)} of {count}";
            btnLfuPrevious.IsEnabled = lfuPageIndex > 0;
            btnLfuNext.IsEnabled = lfuPageIndex + 1 < pages;
            btnExportLfuExcel.IsEnabled = count > 0;
        }


        private void ExportLfuExcel_Click(object sender, RoutedEventArgs e)
        {
            var exportedAt = DateTime.Now;
            var dialog = new SaveFileDialog
            {
                FileName = $"Loss_To_Follow_Up_List_{exportedAt:yyyyMMdd_HHmmss}",
                DefaultExt = ".csv", Filter = "CSV files|*.csv|Excel workbook|*.xlsx"
            };
            if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
            try
            {
                bool excel = dialog.FilterIndex == 2;
                var fileName = Path.ChangeExtension(dialog.FileName, excel ? ".xlsx" : ".csv");
                ReportViewExporter.Export(fileName, dgLfuPatients, lfuRows,
                    $"Loss_To_Follow_Up_{exportedAt:ddMMyy}", excel);
                MessageBox.Show(Window.GetWindow(this), "Loss to Follow Up List exported successfully.", "Export Report");
            }
            catch (Exception ex)
            {
                MessageBox.Show(Window.GetWindow(this), ex.Message, "Export Report", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }


        private void LfuPrevious_Click(object sender, RoutedEventArgs e)
        {
            lfuPageIndex--;
            UpdateLfuPage();
        }


        private void LfuNext_Click(object sender, RoutedEventArgs e)
        {
            lfuPageIndex++;
            UpdateLfuPage();
        }


 }
}
