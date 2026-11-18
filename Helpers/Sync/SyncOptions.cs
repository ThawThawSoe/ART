using System;

namespace OpenMRSLite.Helpers.Sync
{
    /// <summary>
    /// Everything a sync run needs to know. Loaded by SyncConfig from
    /// hubsync.settings.json plus the environment.
    ///
    /// The same settings as HubSync's, less the MySQL connection string: the
    /// source here is this application's own SQLite database, which is already
    /// open by the time a sync can be started.
    /// </summary>
    public sealed class SyncOptions
    {
        /// <summary>Full URL of the gateway route that fronts the hub's ingest.</summary>
        public string IngestUrl { get; set; }

        /// <summary>
        /// The gateway shared secret. From the HUBSYNC_GATEWAY_SECRET environment
        /// variable, never a file: it admits records into a patient database, and
        /// a settings file beside an executable gets copied, mailed and committed.
        /// </summary>
        public string GatewaySecret { get; set; }

        /// <summary>WSO2 APIM subscription name, registered in the hub's api_client.</summary>
        public string Subscription { get; set; }

        /// <summary>Must include patient:write or the hub returns 403.</summary>
        public string Scopes { get; set; } = "patient:write";

        /// <summary>Facility code this installation reports as. Resolved by the hub.</summary>
        public string FacilityCode { get; set; }

        /// <summary>The facility's name as the hub gave it, for display only.</summary>
        public string FacilityName { get; set; }

        /// <summary>The installation's site number. Labels each batch's sourceRef.</summary>
        public string SiteCode { get; set; }

        /// <summary>Records per HTTP batch. The hub's hard ceiling is 5000.</summary>
        public int BatchSize { get; set; } = 500;

        /// <summary>Rows read from SQLite per entity per page. Independent of batch size.</summary>
        public int ReadPageSize { get; set; } = 1000;

        /// <summary>Stop after this many batches. 0 means no limit.</summary>
        public int MaxBatches { get; set; }

        public int MaxAttempts { get; set; } = 4;

        public int RequestTimeoutSeconds { get; set; } = 60;

        /// <summary>Where the watermark file lives. Defaults to %LOCALAPPDATA%\OpenMRSLite\HubSync.</summary>
        public string StateDirectory { get; set; }

        /// <summary>Who ran the sync, recorded on the hub's import_batch. Not a credential.</summary>
        public string SubmittedBy { get; set; }

        public const string SecretEnvVar = "HUBSYNC_GATEWAY_SECRET";

        public static string SecretFromEnvironment()
        {
            // User scope as well as process scope: setx writes the user scope, and
            // a process started before that setx - or by a shortcut that does not
            // re-read the environment - would otherwise see nothing.
            var value = Environment.GetEnvironmentVariable(SecretEnvVar);
            if (string.IsNullOrWhiteSpace(value))
                value = Environment.GetEnvironmentVariable(SecretEnvVar, EnvironmentVariableTarget.User);
            if (string.IsNullOrWhiteSpace(value))
                value = Environment.GetEnvironmentVariable(SecretEnvVar, EnvironmentVariableTarget.Machine);
            return value;
        }

        /// <summary>The signed-in Windows account, as DOMAIN\user, or just user on a workgroup machine.</summary>
        public static string CurrentOperator()
        {
            try
            {
                var user = Environment.UserName;
                if (string.IsNullOrWhiteSpace(user)) return null;

                var domain = Environment.UserDomainName;
                return string.IsNullOrWhiteSpace(domain) ||
                       string.Equals(domain, Environment.MachineName, StringComparison.OrdinalIgnoreCase)
                    ? user
                    : domain + "\\" + user;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Everything that must be present before a run starts, so a
        /// misconfiguration fails on the button press rather than half way through.
        /// </summary>
        /// <param name="requireGateway">
        /// False for a dry run: reading and mapping is worth proving long before
        /// the gateway credentials exist.
        /// </param>
        public string Validate(bool requireGateway)
        {
            if (requireGateway)
            {
                if (string.IsNullOrWhiteSpace(IngestUrl)) return "Ingest URL is not set. Enter it in Sync Settings.";
                Uri uri;
                if (!Uri.TryCreate(IngestUrl, UriKind.Absolute, out uri)) return "Ingest URL is not a valid URL.";
                if (uri.Scheme != Uri.UriSchemeHttps && !uri.IsLoopback)
                    return "Ingest URL must be https, except against localhost.";
                if (string.IsNullOrWhiteSpace(GatewaySecret))
                    return "No gateway secret. Enter it in Sync Settings, or set the " + SecretEnvVar +
                           " environment variable and reopen the application.";
                if (string.IsNullOrWhiteSpace(Subscription)) return "The subscription is not known; it follows the facility, which has not been looked up yet.";
            }
            if (string.IsNullOrWhiteSpace(FacilityCode))
                return "The facility is not known. It is looked up on the hub from this database's site code " +
                       "(" + (SiteCode ?? "none") + ") - test the connection once so the hub can say which facility it is.";
            if (BatchSize < 1 || BatchSize > 5000) return "Batch size must be between 1 and 5000.";
            if (ReadPageSize < 1) return "Read page size must be at least 1.";
            return null;
        }
    }
}
