using System;
using System.ComponentModel;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using NLog;
using OpenMRSLite.DAL;
using OpenMRSLite.Helpers;
using OpenMRSLite.Helpers.Firebase;
using OpenMRSLite.Helpers.Sync;
using OpenMRSLite.Models.Local;

namespace OpenMRSLite.Dialogs
{
    /// <summary>
    /// Interaction logic for SyncDataDialog.xaml
    ///
    /// The Lite counterpart of HubSync's window: dry run, sync, cancel, and a
    /// log of what happened. The engine is Helpers/Sync, a port of HubSync.Core
    /// to this framework version; the source is this application's own SQLite
    /// database rather than an OpenMRS MySQL server, so there is nothing to
    /// connect to on the read side.
    /// </summary>
    public partial class SyncDataDialog : Window
    {
        private static readonly Logger logger = LogManager.GetCurrentClassLogger();

        private CancellationTokenSource _cts;
        private bool _online;
        private bool _serverOk;

        public SyncDataDialog()
        {
            InitializeComponent();
        }

        private async void SyncDataDialog_Loaded(object sender, RoutedEventArgs e)
        {
            loadInstallationInfo();
            await checkConnection();
        }

        private void loadInstallationInfo()
        {
            try
            {
                txtSiteName.Text = ConfigurationModel.getCurrentSiteName();
                txtSiteCode.Text = ConfigurationModel.getCurrentSiteCode();
                txtDbPath.Text = GlobalConst.LocalDbPath;
                txtDbId.Text = GlobalConst.DbId;
                txtAppVersion.Text = GlobalConst.AppVersion;

                var db = LocalDb.Instance.db;
                txtPatientCount.Text = db.Table<PatientModel>().Count().ToString();
                txtVisitCount.Text = db.Table<VisitModel>().Count().ToString();
                txtOutcomeCount.Text = db.Table<OutcomeModel>().Count().ToString();

                var options = SyncConfig.Load();
                showFacility(options, null);

                var who = options.SubmittedBy;
                txtRunAs.Text = who == null ? "Windows account could not be read" : who;

                showLastSync(buildEngine(options));
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Could not read installation details for the sync dialog.");
                txtStatus.Text = "Some installation details could not be read. See events.txt for details.";
            }
        }

        private void showLastSync(SyncEngine engine)
        {
            try
            {
                var w = engine.CurrentWatermark();
                txtLastSync.Text = w.LastRunUtc.HasValue
                    ? w.LastRunUtc.Value.ToLocalTime().ToString("dd-MMM-yyyy HH:mm") +
                      "  -  " + w.TotalRecordsSent + " record(s) sent in total"
                    : "Never";

                // Per record type, as HubSync shows it, and with the file named
                // when there is nothing to report: a bare "never" looks the same
                // whether this really is a first run or a different database's
                // file is being read.
                var described = w.Describe();
                txtWatermark.Text = described != null
                    ? "Up to date to: " + described + "."
                    : "No sync position recorded yet (" + engine.WatermarkPath + ").";
            }
            catch (Exception ex)
            {
                // A corrupt watermark is reported, never silently replaced.
                txtLastSync.Text = "Unreadable";
                txtWatermark.Text = ex.Message;
                appendLog(ex.Message);
            }
        }

        private async void btnSettings_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SyncSettingsDialog { Owner = this };
            if (dialog.ShowDialog() != true) return;

            appendLog("Sync settings saved.");
            loadInstallationInfo();
            await checkConnection();
        }

        /// <summary>
        /// The facility and subscription for the open database: the hub's answer
        /// for its site code, found on the connection test and before each run.
        /// </summary>
        private void showFacility(SyncOptions options, FacilityResolution resolved)
        {
            var site = options.SiteCode ?? "none";
            if (resolved != null && !resolved.Ok)
                txtFacility.Text = "Not found for site " + site + " - " + resolved.Message;
            else if (string.IsNullOrWhiteSpace(options.FacilityCode))
                txtFacility.Text = "Looked up from site " + site + " on the connection test";
            else
                txtFacility.Text = options.FacilityCode + "  /  " + options.Subscription +
                                   "   (" + (string.IsNullOrWhiteSpace(options.FacilityName) ? "" : options.FacilityName + ", ") +
                                   "site " + site +
                                   (resolved != null && resolved.Source == "cache" ? ", last known - hub not reached" : "") + ")";
        }

        private SyncEngine buildEngine(SyncOptions options)
        {
            return new SyncEngine(options, new LiteSourceAdapter(options.FacilityCode), appendLog);
        }

        private static readonly Brush OkBrush = new SolidColorBrush(Color.FromRgb(0x1A, 0x7F, 0x5A));
        private static readonly Brush BadBrush = new SolidColorBrush(Color.FromRgb(0xA3, 0x20, 0x20));
        private static readonly Brush PlainBrush = new SolidColorBrush(Color.FromRgb(0x1B, 0x27, 0x33));

        // Both checks block for seconds, so they run off the UI thread, together.
        private async Task checkConnection()
        {
            setBusy(true);
            btnCancel.IsEnabled = false;
            txtConnection.Text = "Checking...";
            txtConnection.Foreground = PlainBrush;
            txtServer.Text = "Checking...";
            txtServer.Foreground = PlainBrush;
            txtServerDetail.Text = string.Empty;

            var internet = Task.Run(() => new SiteInformationImporter().IsInternetAvailable());
            var server = checkServer();

            try { _online = await internet; }
            catch (Exception ex)
            {
                logger.Error(ex, "Internet check failed.");
                _online = false;
            }
            txtConnection.Text = _online ? "Online" : "Offline";
            txtConnection.Foreground = _online ? OkBrush : BadBrush;

            var check = await server;
            _serverOk = check.Ok;
            txtServer.Text = check.Summary;
            txtServer.Foreground = check.Ok ? OkBrush : BadBrush;
            txtServerDetail.Text = check.Detail ?? string.Empty;
            appendLog("Connection test: internet " + (_online ? "online" : "offline") +
                      ", hub " + check.Summary + (string.IsNullOrEmpty(check.Detail) ? "" : " - " + check.Detail));

            setBusy(false);

            txtStatus.Text = check.Ok
                ? string.Empty
                : "Sync Now is unavailable until the hub connection works. A dry run still works.";
        }

        /// <summary>
        /// Whether the hub accepts this installation. First asks the hub which
        /// facility the open database's site code is - that decides the facility
        /// and subscription tested - then checks them. A missing URL or secret is
        /// answered here, without a request.
        /// </summary>
        private async Task<ServerCheck> checkServer()
        {
            SyncSettings settings;
            SyncOptions options;
            try
            {
                settings = SyncConfig.LoadSettings();
                options = SyncConfig.ToOptions(settings);
                txtServerUrl.Text = string.IsNullOrWhiteSpace(options.IngestUrl) ? "Not set" : options.IngestUrl;
            }
            catch (Exception ex)
            {
                return new ServerCheck { Summary = "Settings unreadable", Detail = ex.Message };
            }

            if (string.IsNullOrWhiteSpace(options.IngestUrl) || string.IsNullOrWhiteSpace(options.GatewaySecret))
                return new ServerCheck { Summary = "Not configured", Detail = options.Validate(requireGateway: true) };

            var resolved = await SyncConfig.ResolveFacilityAsync(settings, options, CancellationToken.None);
            showFacility(options, resolved);
            appendLog("Facility: " + resolved.Describe());
            if (!resolved.Ok)
                return new ServerCheck { Summary = "Facility not found", Detail = resolved.Message };

            var invalid = options.Validate(requireGateway: true);
            if (invalid != null)
                return new ServerCheck { Summary = "Not configured", Detail = invalid };

            try
            {
                using (var client = new IngestClient(options))
                using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20)))
                {
                    return await client.TestAsync(cts.Token);
                }
            }
            catch (OperationCanceledException)
            {
                return new ServerCheck { Summary = "Unreachable", Detail = "The server did not answer within 20 seconds." };
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Hub connection test failed.");
                return new ServerCheck { Summary = "Error", Detail = ex.Message };
            }
        }

        private async void btnCheckConnection_Click(object sender, RoutedEventArgs e)
        {
            txtStatus.Text = string.Empty;
            await checkConnection();
        }

        private async void btnDryRun_Click(object sender, RoutedEventArgs e)
        {
            await run(dryRun: true);
        }

        private async void btnSyncNow_Click(object sender, RoutedEventArgs e)
        {
            // Said from the facility the hub named for this database (found by the
            // connection test that enabled this button), so the person confirming
            // sees which facility the records will be filed under.
            var options = SyncConfig.Load();
            var answer = MessageBox.Show(this,
                "This sends records from this database to the Holistic HIV Hub:\n" +
                "  - patients, and their visits\n" +
                "  - outcomes: deaths and transfers out\n" +
                "  - hepatitis C treatment records\n\n" +
                "Facility:  " + (options.FacilityCode == null ? "(not found)" :
                    options.FacilityCode + (string.IsNullOrWhiteSpace(options.FacilityName) ? "" : " - " + options.FacilityName)) +
                "  (site " + (options.SiteCode ?? "none") + ")\n" +
                "Server:    " + (options.IngestUrl ?? "(not set)") + "\n\n" +
                "The server saves them straight away. A patient already there (same ART number), or a visit " +
                "or outcome already there, is updated only if it was changed here since; otherwise it is " +
                "left as it is. A visit is matched by day: on a day the server already has a visit for that " +
                "patient at this facility, that visit is updated rather than a second one added; on a day it " +
                "has one at another facility, this visit is left out. Anything else new is added.\n\n" +
                "Names, NRC numbers, phone numbers and treatment supporter details are not sent. " +
                "Patients whose ART number is missing, not in the expected format, or shared with another " +
                "patient are held back, with all their records, and listed in the log.\n\n" +
                "Continue?",
                "Sync Now", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (answer != MessageBoxResult.Yes) return;

            await run(dryRun: false);
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            if (_cts != null)
            {
                btnCancel.IsEnabled = false;
                txtStatus.Text = "Cancelling after the current batch...";
                _cts.Cancel();
            }
        }

        private void btnResync_Click(object sender, RoutedEventArgs e)
        {
            var answer = MessageBox.Show(this,
                "The next sync will send every record in this database again, not only the ones changed " +
                "since the last sync.\n\nNothing is duplicated: records the hub already has are matched and " +
                "left alone unless they changed here since, but it takes longer. Use this after the hub was reset or if records are missing there.\n\nContinue?",
                "Resend everything", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (answer != MessageBoxResult.Yes) return;

            try
            {
                var engine = buildEngine(SyncConfig.Load());
                engine.ResetWatermark();
                appendLog("Sync position cleared (" + engine.WatermarkPath + "). The next sync sends everything.");
                showLastSync(engine);
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Could not reset the sync position.");
                txtStatus.Text = "Could not reset: " + ex.Message;
            }
        }

        private async Task run(bool dryRun)
        {
            var label = dryRun ? "Dry run" : "Sync";
            txtLog.Clear();
            txtStatus.Text = dryRun ? "Reading and mapping records..." : "Syncing...";
            setBusy(true);

            _cts = new CancellationTokenSource();
            SyncEngine engine = null;
            SyncOptions options = null;
            SyncReport report = null;
            try
            {
                // The facility is asked for again, every run: the database may have
                // been changed since the dialog opened, and every record is filed
                // under this. A dry run may use the last known answer offline; a
                // sync has just passed a connection test, so it gets a fresh one.
                var settings = SyncConfig.LoadSettings();
                options = SyncConfig.ToOptions(settings);
                var resolved = await SyncConfig.ResolveFacilityAsync(settings, options, _cts.Token);
                showFacility(options, resolved);
                appendLog("Facility: " + resolved.Describe());
                if (!resolved.Ok || (!dryRun && resolved.Source != "server"))
                {
                    txtStatus.Text = label + " not started: " +
                                     (resolved.Ok ? "the hub could not confirm the facility just now." : resolved.Message);
                    return;
                }

                appendLog(label + " started by " + (options.SubmittedBy ?? "unknown") +
                          " for facility " + options.FacilityCode + ".");
                engine = buildEngine(options);
                report = await engine.RunAsync(dryRun, _cts.Token);
            }
            catch (OperationCanceledException)
            {
                appendLog("Cancelled. Records already acknowledged by the hub stay sent; " +
                          "the rest go on the next sync.");
                txtStatus.Text = label + " cancelled.";
            }
            catch (Exception ex)
            {
                logger.Error(ex, label + " failed.");
                appendLog("ERROR: " + ex.Message);
                txtStatus.Text = label + " failed: " + ex.Message;
                MessageBox.Show(this, label + " failed:\n\n" + ex.Message, label,
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _cts.Dispose();
                _cts = null;
                setBusy(false);
                if (engine != null) showLastSync(engine);
            }

            if (report == null) return;

            txtStatus.Text = summarise(report);

            // The same words as the pop-up, in the window's log and the log file.
            var finished = finishedMessage(report);
            foreach (var line in finished.Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries))
                appendLog(line);

            var icon = report.Succeeded ? MessageBoxImage.Information : MessageBoxImage.Warning;
            var patientReport = report.DryRun ? null : await writePatientReport(engine, options, report);
            if (patientReport == null)
            {
                MessageBox.Show(this, finished, label, MessageBoxButton.OK, icon);
                return;
            }

            if (MessageBox.Show(this, finished + "\n\n" + patientReport + "\n\nOpen the report now?", label,
                    MessageBoxButton.YesNo, icon) == MessageBoxResult.Yes)
                openReport(_lastReportPath);
        }

        private string _lastReportPath;

        /// <summary>
        /// Every patient not imported to the hub, with the reason, in an Excel
        /// file under Documents. Returns the lines for the finish message, or null
        /// when the report could not be written - that never fails the sync.
        /// </summary>
        private async Task<string> writePatientReport(SyncEngine engine, SyncOptions options, SyncReport report)
        {
            try
            {
                var position = engine.CurrentWatermark().Position(SyncEntities.Patient);
                var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                                          "OpenMRS Lite", "Sync Reports");

                var result = await Task.Run(() => SyncPatientReport.Build(LocalDb.Instance.db, position, report.NotWritten));
                _lastReportPath = await Task.Run(() => SyncPatientReport.Write(result, report, options, folder));

                var sb = new StringBuilder();
                sb.AppendLine("Patients: " + result.Total + " in total, " + result.Imported + " imported to the server, " +
                              result.NotSynced.Count + " not synced.");
                foreach (var kv in result.ByReason())
                    sb.AppendLine("  " + kv.Key + ": " + kv.Value);
                sb.AppendLine();
                sb.Append("Patient report: " + _lastReportPath);
                var text = sb.ToString();

                foreach (var line in text.Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries))
                    appendLog(line);
                return text;
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Could not write the sync patient report.");
                appendLog("The patient report could not be written: " + ex.Message);
                return null;
            }
        }

        private void openReport(string path)
        {
            try
            {
                System.Diagnostics.Process.Start(path);
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Could not open " + path);
                MessageBox.Show(this, "The report could not be opened.\n\n" + path + "\n\n" + ex.Message, "Sync",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        /// <summary>
        /// The pop-up at the end of a run: the outcome in a few lines. The full
        /// summary, with every held-back ART number, stays in the window below.
        /// </summary>
        private static string finishedMessage(SyncReport report)
        {
            var sb = new StringBuilder();
            var what = report.DryRun ? "Dry run" : "Sync";

            if (!report.Succeeded)
            {
                sb.AppendLine(what + " stopped before it finished:");
                sb.AppendLine(report.StoppedBecause);
                if (!report.DryRun && report.RecordsSent > 0)
                {
                    sb.AppendLine();
                    sb.AppendLine(report.RecordsSent + " record(s) were sent before it stopped; the rest go on the next sync.");
                }
                return sb.ToString().TrimEnd();
            }

            if (report.DryRun)
            {
                sb.AppendLine("Dry run finished - nothing was sent.");
                sb.AppendLine("Would send " + report.DescribeCounts() + ".");
            }
            else if (report.RecordsSent == 0)
            {
                sb.AppendLine("Sync finished - nothing has changed since the last sync.");
            }
            else
            {
                sb.AppendLine("Sync finished.");
                sb.AppendLine("Sent " + report.DescribeCounts() + ".");
                var written = report.DescribeWritten();
                if (written.Count > 0)
                {
                    sb.AppendLine();
                    foreach (var line in written) sb.AppendLine(line);
                }
            }

            if (report.HitBatchCap)
            {
                sb.AppendLine();
                sb.AppendLine("Stopped at the batch limit; run again to send the rest.");
            }

            var held = report.DescribeHeldPatients();
            if (held.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Not sent - correct these patients (PatientId):");
                foreach (var line in held) sb.AppendLine(line);
            }

            return sb.ToString().TrimEnd();
        }

        private void setBusy(bool busy)
        {
            pbar.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
            pbar.IsIndeterminate = busy;

            btnDryRun.IsEnabled = !busy;
            // Gated on the hub, not the internet ping: a hub on the local network
            // or on this machine is reachable with no internet at all, and one
            // that refuses this installation fails the sync whatever the ping says.
            btnSyncNow.IsEnabled = !busy && _serverOk;
            btnResync.IsEnabled = !busy;
            btnSettings.IsEnabled = !busy;
            btnCheckArt.IsEnabled = !busy;
            btnCheckConnection.IsEnabled = !busy;
            btnCancel.IsEnabled = busy;
        }

        private void btnCheckArt_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new CheckArtNumberDialog { Owner = this };
            dialog.ShowDialog();
            if (dialog.Changed)
                appendLog("ART numbers corrected; those patients go on the next sync.");
        }

        // Called from the engine's worker threads.
        private void appendLog(string line)
        {
            logger.Info(line);
            Dispatcher.BeginInvoke(new Action(() =>
            {
                txtLog.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + line + Environment.NewLine);
                txtLog.ScrollToEnd();
            }));
        }

        private static string summarise(SyncReport report)
        {
            var sb = new StringBuilder();
            var what = report.DryRun ? "Dry run" : "Sync";

            if (!report.Succeeded)
            {
                sb.AppendLine(what + " stopped: " + report.StoppedBecause);
                if (!report.DryRun && report.RecordsSent > 0)
                    sb.AppendLine(report.RecordsSent + " record(s) were sent before it stopped; the rest go on the next sync.");
            }
            else if (report.DryRun)
            {
                sb.AppendLine("Dry run complete - nothing was sent.");
                sb.AppendLine("Would send " + report.DescribeCounts() + " in " + report.BatchesSent + " batch(es).");
            }
            else if (report.RecordsSent == 0)
            {
                sb.AppendLine("Sync complete - nothing has changed since the last sync.");
            }
            else
            {
                sb.AppendLine("Sync complete - sent " + report.DescribeCounts() + " in " + report.BatchesSent + " batch(es).");
            }

            foreach (var line in report.DescribeWritten()) sb.AppendLine(line);

            if (report.HitBatchCap)
                sb.AppendLine("Stopped at the configured batch limit (MaxBatches); run again to continue.");

            if (report.RejectedArtIds.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine(report.RejectedArtIds.Count + " ART number(s) are not in the expected format and were not sent " +
                              "(see the log). Expected " + ArtNumber.Expected + ".");
            }

            if (report.DuplicateArtIds.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine(report.DuplicateArtIds.Count + " ART number(s) are used by more than one patient. Those " +
                              "patients and their visits, outcomes and hepatitis C records were not sent:");
                foreach (var kv in report.DuplicateArtIds)
                    sb.AppendLine("  - " + kv.Key);
                sb.AppendLine("Give each patient their own ART number in the white card; they sync once it is unique.");
            }

            var held = report.DescribeHeldPatients();
            if (held.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Patients not sent (PatientId):");
                foreach (var line in held) sb.AppendLine(line);
            }

            foreach (var n in report.Notes)
            {
                sb.AppendLine();
                sb.AppendLine(n);
            }

            if (report.Unmapped.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Coded values with no hub equivalent (left unset rather than guessed):");
                foreach (var u in report.Unmapped) sb.AppendLine("  - " + u);
            }

            return sb.ToString().TrimEnd();
        }

        private void SyncDataDialog_Closing(object sender, CancelEventArgs e)
        {
            if (_cts == null) return;

            // Closing mid-run would leave the engine writing to a window that is
            // gone. Ask for a cancel instead; the watermark is only ever advanced
            // after the hub acknowledges, so stopping is always safe.
            e.Cancel = true;
            btnCancel_Click(this, new RoutedEventArgs());
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
