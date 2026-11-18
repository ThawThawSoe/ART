using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using NLog;
using OfficeOpenXml;
using OpenMRSLite.DAL;
using OpenMRSLite.Helpers;
using OpenMRSLite.Helpers.Sync;

namespace OpenMRSLite.Dialogs
{
    /// <summary>
    /// Lists patients whose ART number is not in the expected format and
    /// corrects them. Converted starts as the tool's own padded suggestion and
    /// can be typed over, which is how a number the converter will not guess at
    /// gets corrected by hand.
    /// </summary>
    public partial class CheckArtNumberDialog : Window
    {
        private static readonly Logger logger = LogManager.GetCurrentClassLogger();
        private const string TITLE = "Check ART Number";

        private readonly ObservableCollection<ArtNumberIssue> rows = new ObservableCollection<ArtNumberIssue>();

        /// <summary>True once any number has been written, so the caller can refresh.</summary>
        public bool Changed { get; private set; }

        public CheckArtNumberDialog()
        {
            InitializeComponent();
            dgResults.ItemsSource = rows;
        }

        private void CheckArtNumberDialog_Loaded(object sender, RoutedEventArgs e)
        {
            check();
        }

        private void btnCheck_Click(object sender, RoutedEventArgs e)
        {
            check();
        }

        private async void check()
        {
            setBusy(true);
            rows.Clear();

            ArtNumberCheckResult found = null;
            try
            {
                found = await Task.Run(() => ArtNumberChecker.Run(LocalDb.Instance.db));
            }
            catch (Exception ex)
            {
                logger.Error(ex, "ART number check failed.");
                txtSummary.Text = "The check could not be completed.";
                MessageBox.Show(this, "The check could not be completed.\n\n" + ex.Message, TITLE,
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            finally
            {
                setBusy(false);
            }

            foreach (var issue in found.Issues) rows.Add(issue);

            var suggested = found.Issues.Count(x => !string.IsNullOrEmpty(x.Converted));
            if (found.Issues.Count == 0)
                txtSummary.Text = found.Checked + " ART number(s) checked, all are in the expected format. (" +
                                  found.Blank + " patient(s) have no ART number, not checked.)";
            else
                txtSummary.Text = found.Checked + " ART number(s) checked, " + found.Issues.Count + " are not in the " +
                                  "expected format (" + suggested + " filled in for you, " +
                                  (found.Issues.Count - suggested) + " left blank to type in yourself). (" +
                                  found.Blank + " patient(s) have no ART number, not checked.)";

            btnConvert.IsEnabled = found.Issues.Count > 0;
            btnExport.IsEnabled = found.Issues.Count > 0;
        }

        /// <summary>
        /// Applies whatever the Converted column holds, whether this tool filled
        /// it in or somebody typed it. A row left blank is passed over. A value not
        /// in the expected format is refused rather than written, so a slip of the
        /// keyboard cannot put a bad number into the database.
        /// </summary>
        private async void btnConvert_Click(object sender, RoutedEventArgs e)
        {
            // a cell still being edited has not reached the bound object yet
            dgResults.CommitEdit(DataGridEditingUnit.Row, true);

            var toApply = new List<ArtNumberIssue>();
            var rejected = new List<string>();
            var leftBlank = 0;

            foreach (var row in rows)
            {
                var typed = (row.Converted ?? "").Trim();
                if (typed.Length == 0)
                {
                    leftBlank++;
                    continue;
                }

                if (!ArtNumberChecker.IsValid(typed))
                {
                    rejected.Add(row.Value + " -> '" + typed + "'");
                    continue;
                }

                row.Converted = typed;
                toApply.Add(row);
            }

            if (rejected.Count > 0)
            {
                var detail = string.Join("\n", rejected.Take(10));
                if (rejected.Count > 10) detail += "\n... and " + (rejected.Count - 10) + " more.";
                MessageBox.Show(this, rejected.Count + " value(s) are not in the expected format and will not be saved:\n\n" +
                                      detail + "\n\nExpected " + ArtNumber.Expected + ".\n\n" +
                                      "Correct them, or clear them to leave those numbers alone.",
                    TITLE, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (toApply.Count == 0)
            {
                MessageBox.Show(this, "There is nothing to convert. Type the correct number in the Converted column first.",
                    TITLE, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var blankNote = leftBlank > 0
                ? "\n\n" + leftBlank + " row(s) with an empty Converted box will be left as they are."
                : "";
            if (MessageBox.Show(this, toApply.Count + " ART number(s) will be rewritten as shown in the Converted column." +
                                      blankNote + "\n\nThe corrected patients are sent to the hub on the next sync.\n\n" +
                                      "Are you sure? This cannot be undone.",
                    TITLE, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            setBusy(true);
            ArtNumberConvertResult outcome;
            try
            {
                outcome = await Task.Run(() => ArtNumberChecker.Convert(LocalDb.Instance.db, toApply));
            }
            catch (Exception ex)
            {
                logger.Error(ex, "ART number conversion failed.");
                setBusy(false);
                MessageBox.Show(this, "Nothing was changed.\n\n" + ex.Message, TITLE,
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // A record of every change, old and new, for anyone tracing a number later.
            foreach (var row in outcome.Applied)
                logger.Info("ART number corrected: patient " + row.PatientId + " '" + row.Value + "' -> '" + row.Converted + "'");
            foreach (var c in outcome.Collisions)
                logger.Info("ART number not corrected, number already in use: " + c);

            Changed |= outcome.Converted > 0;

            var message = outcome.Converted + " ART number(s) corrected.";
            if (outcome.Collisions.Count > 0)
                message += "\n\n" + outcome.Collisions.Count + " skipped because another patient already uses the " +
                           "corrected number:\n\n" + string.Join("\n", outcome.Collisions.Take(10)) +
                           (outcome.Collisions.Count > 10 ? "\n... and " + (outcome.Collisions.Count - 10) + " more (see the log)." : "");
            MessageBox.Show(this, message, TITLE, MessageBoxButton.OK,
                outcome.Collisions.Count > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);

            // re-run so the screen shows what is left rather than the now stale list
            check();
        }

        private void btnExport_Click(object sender, RoutedEventArgs e)
        {
            dgResults.CommitEdit(DataGridEditingUnit.Row, true);
            if (rows.Count == 0) return;

            var dialog = new SaveFileDialog
            {
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                FileName = "ArtNumber_Issues_" + DateTime.Today.ToString("yyyyMMdd") + ".xlsx",
                DefaultExt = ".xlsx",
                Filter = "Microsoft Excel Files|*.xlsx|All Files|*.*",
                OverwritePrompt = true
            };
            if (dialog.ShowDialog(this) != true) return;

            try
            {
                var fi = new FileInfo(dialog.FileName);
                if (fi.Exists) fi.Delete();

                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
                using (var p = new ExcelPackage(fi))
                {
                    var ws = p.Workbook.Worksheets.Add("ART Number Issues");
                    ws.Cells[1, 1].Value = "Patient Id";
                    ws.Cells[1, 2].Value = "Patient Name";
                    ws.Cells[1, 3].Value = "ART Number";
                    ws.Cells[1, 4].Value = "Problem";
                    ws.Cells[1, 5].Value = "Converted";
                    ws.Cells[1, 1, 1, 5].Style.Font.Bold = true;

                    var r = 2;
                    foreach (var item in rows)
                    {
                        ws.Cells[r, 1].Value = item.PatientId;
                        ws.Cells[r, 2].Value = item.PatientName;
                        // kept as text so Excel cannot reinterpret a malformed number as a date
                        ws.Cells[r, 3].Style.Numberformat.Format = "@";
                        ws.Cells[r, 3].Value = item.Value;
                        ws.Cells[r, 4].Value = item.Problem;
                        ws.Cells[r, 5].Style.Numberformat.Format = "@";
                        ws.Cells[r, 5].Value = item.Converted;
                        r++;
                    }

                    ws.Cells[1, 1, r - 1, 5].AutoFitColumns();
                    p.Save();
                }
            }
            catch (Exception ex)
            {
                logger.Error(ex, "ART number export failed.");
                MessageBox.Show(this, "The file could not be saved.\n\n" + ex.Message, TITLE,
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            MessageBox.Show(this, rows.Count + " ART number(s) exported to\n" + dialog.FileName, TITLE,
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void setBusy(bool busy)
        {
            pbar.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
            pbar.IsIndeterminate = busy;

            btnCheck.IsEnabled = !busy;
            dgResults.IsEnabled = !busy;
            if (busy)
            {
                btnConvert.IsEnabled = false;
                btnExport.IsEnabled = false;
            }
        }
    }
}
