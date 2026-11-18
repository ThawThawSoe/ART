using System;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using NLog;
using OpenMRSLite.Helpers.Sync;
using OpenMRSLite.Models.Local;

namespace OpenMRSLite.Dialogs
{
    /// <summary>
    /// Edits hubsync.settings.json - the Lite counterpart of the Hub group in
    /// HubSync's window.
    ///
    /// Two differences from HubSync, both because the source is this
    /// application's own database rather than OpenMRS over MySQL: there are no
    /// database connection fields, and the facility is looked up on the hub from
    /// the open database's site code rather than read out of the database.
    ///
    /// Nothing is written until Save, and Save refuses a form that would not
    /// work - so an accidental click can never replace a working configuration
    /// with a half-filled one. Test connection checks what is on screen without
    /// saving it.
    /// </summary>
    public partial class SyncSettingsDialog : Window
    {
        private static readonly Logger logger = LogManager.GetCurrentClassLogger();

        private static readonly Brush OkBrush = new SolidColorBrush(Color.FromRgb(0x1A, 0x7F, 0x5A));
        private static readonly Brush BadBrush = new SolidColorBrush(Color.FromRgb(0xA3, 0x20, 0x20));
        private static readonly Brush MutedBrush = new SolidColorBrush(Color.FromRgb(0x8A, 0x99, 0xA8));

        private SyncSettings _settings;
        private bool _removeStoredSecret;

        public SyncSettingsDialog()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            _settings = SyncConfig.LoadSettings();

            txtIngestUrl.Text = _settings.IngestUrl;
            txtBatchSize.Text = (_settings.BatchSize > 0 ? _settings.BatchSize : 500).ToString();
            txtReadPageSize.Text = (_settings.ReadPageSize > 0 ? _settings.ReadPageSize : 1000).ToString();

            // Shown, not editable: it is read from the Windows session, and a box
            // someone could type in would suggest the hub checks it. It does not.
            var who = SyncOptions.CurrentOperator();
            txtRunAs.Text = who == null
                ? "The Windows account could not be read. Batches will arrive unattributed."
                : who + " - recorded against every batch sent from this computer.";
            txtRunAs.Foreground = who == null ? BadBrush : txtRunAs.Foreground;

            showFacility(SyncConfig.ToOptions(_settings), null);
            refreshSecretState();

            if (_settings.LoadProblem != null) showResult(false, _settings.LoadProblem);
        }

        /// <summary>The facility for the open database: last known, or just looked up.</summary>
        private void showFacility(SyncOptions options, FacilityResolution resolved)
        {
            txtSiteCode.Text = options.SiteCode ?? "none - this database has no SITE_CODE";
            if (resolved != null && !resolved.Ok)
            {
                txtFacility.Text = resolved.Message;
                txtFacility.Foreground = BadBrush;
                txtSubscription.Text = "-";
            }
            else if (string.IsNullOrWhiteSpace(options.FacilityCode))
            {
                txtFacility.Text = "Not looked up yet - press Test connection.";
                txtFacility.Foreground = MutedBrush;
                txtSubscription.Text = "-";
            }
            else
            {
                txtFacility.Text = options.FacilityCode +
                                   (string.IsNullOrWhiteSpace(options.FacilityName) ? "" : " - " + options.FacilityName) +
                                   (resolved == null ? "  (last known)" : resolved.Source == "cache" ? "  (last known; hub not reached)" : "  (from the hub)");
                txtFacility.Foreground = resolved != null && resolved.Source == "server" ? OkBrush : txtRunAs.Foreground;
                txtSubscription.Text = options.Subscription;
            }
        }

        private void refreshSecretState()
        {
            var env = SyncOptions.SecretFromEnvironment();
            var typed = pwdSecret.Password;

            if (!string.IsNullOrWhiteSpace(env))
            {
                txtSecretState.Text = "In use: the " + SyncOptions.SecretEnvVar + " environment variable (" + env.Length +
                                      " characters). It takes priority over anything stored here.";
                txtSecretState.Foreground = OkBrush;
            }
            else if (typed.Length > 0)
            {
                txtSecretState.Text = typed.Length + " characters. Will be stored encrypted for this Windows account when saved.";
                txtSecretState.Foreground = MutedBrush;
            }
            else if (!_removeStoredSecret && _settings.SecretSource == "settings")
            {
                txtSecretState.Text = "Stored, encrypted for this Windows account. Leave blank to keep it.";
                txtSecretState.Foreground = OkBrush;
            }
            else if (!_removeStoredSecret && _settings.SecretSource == "unreadable")
            {
                txtSecretState.Text = "A stored secret exists but cannot be read by this Windows account " +
                                      "(the settings file came from another computer or user). Enter it again.";
                txtSecretState.Foreground = BadBrush;
            }
            else
            {
                txtSecretState.Text = "Not set. Nothing can be sent until it is. Ask the hub administrator for it.";
                txtSecretState.Foreground = BadBrush;
            }

            btnClearSecret.IsEnabled = !_removeStoredSecret && !string.IsNullOrWhiteSpace(_settings.GatewaySecret);
        }

        private void pwdSecret_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (pwdSecret.Password.Length > 0) _removeStoredSecret = false;
            refreshSecretState();
        }

        private void btnClearSecret_Click(object sender, RoutedEventArgs e)
        {
            pwdSecret.Clear();
            _removeStoredSecret = true;
            refreshSecretState();
        }

        /// <summary>
        /// The settings as they stand on screen, or null and a reason. Nothing is
        /// saved here.
        /// </summary>
        private SyncSettings readForm(out string problem)
        {
            problem = null;

            int batch, page;
            if (!int.TryParse(txtBatchSize.Text.Trim(), out batch) || batch < 1 || batch > 5000)
                problem = "Batch size must be a whole number from 1 to 5000.";
            else if (!int.TryParse(txtReadPageSize.Text.Trim(), out page) || page < 1)
                problem = "Rows read per page must be a whole number of at least 1.";
            else
            {
                var url = (txtIngestUrl.Text ?? "").Trim();
                Uri uri;
                if (url.Length > 0 && !Uri.TryCreate(url, UriKind.Absolute, out uri))
                    problem = "The ingest URL is not a valid address.";
                else if (url.Length > 0 && Uri.TryCreate(url, UriKind.Absolute, out uri) &&
                         uri.Scheme != Uri.UriSchemeHttps && !uri.IsLoopback)
                    problem = "The ingest URL must start with https:// unless the hub runs on this computer.";
                else
                {
                    var s = new SyncSettings
                    {
                        IngestUrl = url,
                        Scopes = string.IsNullOrWhiteSpace(_settings.Scopes) ? "patient:write" : _settings.Scopes,
                        BatchSize = batch,
                        ReadPageSize = page,
                        MaxBatches = _settings.MaxBatches,
                        StateDirectory = _settings.StateDirectory,
                        GatewaySecret = _removeStoredSecret ? null : _settings.GatewaySecret,
                        // The hub's answers so far, including one a test just got.
                        FacilityBySite = _settings.FacilityBySite,
                    };
                    if (pwdSecret.Password.Length > 0) s.SetSecret(pwdSecret.Password);
                    return s;
                }
            }
            return null;
        }

        private async void btnTest_Click(object sender, RoutedEventArgs e)
        {
            string problem;
            var form = readForm(out problem);
            if (form == null) { showResult(false, problem); return; }

            var options = SyncConfig.ToOptions(form);
            if (string.IsNullOrWhiteSpace(options.IngestUrl) || string.IsNullOrWhiteSpace(options.GatewaySecret))
            {
                showResult(false, "Not ready: " + options.Validate(requireGateway: true));
                return;
            }

            btnTest.IsEnabled = btnSave.IsEnabled = false;
            showResult(null, "Asking " + options.IngestUrl + " which facility site " + (options.SiteCode ?? "none") + " is ...");
            try
            {
                // Which facility this database is, from the hub. Kept on the form,
                // not saved: Save writes it with everything else.
                var resolved = await SyncConfig.ResolveFacilityAsync(form, options, CancellationToken.None, persist: false);
                _settings.FacilityBySite = form.FacilityBySite;
                showFacility(options, resolved);
                if (!resolved.Ok) { showResult(false, resolved.Message); return; }

                var invalid = options.Validate(requireGateway: true);
                if (invalid != null) { showResult(false, "Not ready: " + invalid); return; }

                ServerCheck check;
                using (var client = new IngestClient(options))
                using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20)))
                    check = await client.TestAsync(cts.Token);

                showResult(check.Ok, check.Summary + ". " + check.Detail +
                                     (check.Ok ? "\nSave to keep these settings." : ""));
            }
            catch (OperationCanceledException)
            {
                showResult(false, "Unreachable. The server did not answer within 20 seconds.");
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Sync settings connection test failed.");
                showResult(false, "Error: " + ex.Message);
            }
            finally
            {
                btnTest.IsEnabled = btnSave.IsEnabled = true;
            }
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            string problem;
            var form = readForm(out problem);
            if (form == null) { showResult(false, "Not saved: " + problem); return; }

            try
            {
                SyncConfig.SaveSettings(form);
                logger.Info("Sync settings saved: " + form.IngestUrl + ".");
                DialogResult = true;
            }
            catch (Exception ex)
            {
                // Most often: the application folder is read-only for this account
                // (installed under Program Files).
                logger.Error(ex, "Could not save sync settings.");
                showResult(false, "Could not save " + SyncConfig.SettingsPath + ": " + ex.Message);
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void showResult(bool? ok, string text)
        {
            txtResult.Text = text;
            txtResult.Foreground = ok == true ? OkBrush : ok == false ? BadBrush : MutedBrush;
        }
    }
}
