using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using OpenMRSLite.Models.Local;

namespace OpenMRSLite.Helpers.Sync
{
    /// <summary>A facility the hub named for a site code, remembered for offline use.</summary>
    public sealed class CachedFacility
    {
        public string FacilityCode { get; set; }
        public string Name { get; set; }
        public DateTime CheckedUtc { get; set; }
    }

    /// <summary>
    /// hubsync.settings.json as this application reads and writes it - the same
    /// file HubSync uses, less its MySQL fields.
    ///
    /// No facility code, subscription or site code: those follow the database
    /// that is open, not the installation. The site code is the database's own
    /// (Configurations.SITE_CODE), the hub is asked which facility that is, and
    /// the subscription is named after the answer - see SyncConfig.ResolveFacilityAsync.
    /// A typed facility code went stale the moment a different database was
    /// opened, and everything then synced under the previous facility.
    /// </summary>
    public sealed class SyncSettings
    {
        public string IngestUrl { get; set; } = "";
        public string Scopes { get; set; } = "patient:write";

        /// <summary>
        /// The gateway secret, DPAPI-encrypted for the Windows account that saved
        /// it - never in the clear. The HUBSYNC_GATEWAY_SECRET environment variable
        /// wins over this when both are set.
        /// </summary>
        public string GatewaySecret { get; set; }

        public int BatchSize { get; set; } = 500;
        public int ReadPageSize { get; set; } = 1000;
        public int MaxBatches { get; set; }

        /// <summary>Where watermark files live. Blank means %LOCALAPPDATA%\OpenMRSLite\HubSync.</summary>
        public string StateDirectory { get; set; }

        /// <summary>
        /// The hub's last answer for each site code, so a dry run - which needs no
        /// connection - still knows the facility. Refreshed from the hub on every
        /// connection test and sync; never typed.
        /// </summary>
        public Dictionary<string, CachedFacility> FacilityBySite { get; set; } =
            new Dictionary<string, CachedFacility>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Why the file was not used, or null. Shown, not thrown.</summary>
        [JsonIgnore]
        public string LoadProblem { get; set; }

        /// <summary>Where the secret in effect comes from, for display.</summary>
        [JsonIgnore]
        public string SecretSource
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(SyncOptions.SecretFromEnvironment()))
                    return "environment";
                if (!string.IsNullOrWhiteSpace(ProtectedSecret.Unprotect(GatewaySecret)))
                    return "settings";
                return !string.IsNullOrWhiteSpace(GatewaySecret) ? "unreadable" : null;
            }
        }

        public void SetSecret(string plaintext)
        {
            GatewaySecret = string.IsNullOrEmpty(plaintext) ? null : ProtectedSecret.Protect(plaintext);
        }

        /// <summary>The subscription the hub activates on first sync for this facility.</summary>
        public static string ConventionalSubscription(string facilityCode)
        {
            return string.IsNullOrWhiteSpace(facilityCode)
                ? "" : "openmrs-" + facilityCode.Trim().ToLowerInvariant();
        }
    }

    /// <summary>The outcome of working out which facility this database is.</summary>
    public sealed class FacilityResolution
    {
        public bool Ok { get; set; }
        public string SiteCode { get; set; }
        public string FacilityCode { get; set; }
        public string Name { get; set; }
        /// <summary>"server" when the hub answered just now, "cache" when its earlier answer was used.</summary>
        public string Source { get; set; }
        /// <summary>Why it failed, or a warning (the cache was used because the hub could not be reached).</summary>
        public string Message { get; set; }

        public string Describe()
        {
            if (!Ok) return Message;
            var text = FacilityCode + (string.IsNullOrWhiteSpace(Name) ? "" : " " + Name) + " (site " + SiteCode + ")";
            return Source == "cache" ? text + " - last known; " + Message : text;
        }
    }

    /// <summary>
    /// Loads and saves the sync settings, turns them into SyncOptions, and works
    /// out the facility from the open database.
    /// </summary>
    public static class SyncConfig
    {
        public const string SettingsFileName = "hubsync.settings.json";

        public static string SettingsPath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, SettingsFileName); }
        }

        public static SyncSettings LoadSettings(string path = null)
        {
            path = path ?? SettingsPath;
            try
            {
                if (!File.Exists(path)) return new SyncSettings();
                var s = JsonConvert.DeserializeObject<SyncSettings>(File.ReadAllText(path)) ?? new SyncSettings();
                if (s.FacilityBySite == null)
                    s.FacilityBySite = new Dictionary<string, CachedFacility>(StringComparer.OrdinalIgnoreCase);
                else
                    s.FacilityBySite = new Dictionary<string, CachedFacility>(s.FacilityBySite, StringComparer.OrdinalIgnoreCase);
                return s;
            }
            catch (Exception ex)
            {
                // A broken file must not stop the window opening - it is needed to
                // fix the file. Saving replaces it, so the operator is told.
                return new SyncSettings
                {
                    LoadProblem = SettingsFileName + " could not be read (" + ex.Message.Split('.')[0] +
                                  "). Defaults are shown; saving replaces it.",
                };
            }
        }

        /// <summary>
        /// Written beside the executable, replacing rather than overwriting in
        /// place so a failure part-way cannot leave half a file.
        /// </summary>
        public static void SaveSettings(SyncSettings settings, string path = null)
        {
            path = path ?? SettingsPath;
            var json = JsonConvert.SerializeObject(settings, Formatting.Indented,
                new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, json);
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        public static SyncOptions Load(string path = null)
        {
            return ToOptions(LoadSettings(path));
        }

        /// <summary>The open database's own site code - Configurations.SITE_CODE.</summary>
        public static string CurrentSiteCode()
        {
            try { return Trim(ConfigurationModel.getCurrentSiteCode()); }
            catch (Exception) { return null; }
        }

        /// <summary>
        /// Options for the database that is open now. The facility and
        /// subscription are the hub's last known answer for this site code, if
        /// there is one; ResolveFacilityAsync asks again.
        /// </summary>
        public static SyncOptions ToOptions(SyncSettings file)
        {
            var options = new SyncOptions
            {
                IngestUrl = Trim(file.IngestUrl),
                Scopes = string.IsNullOrWhiteSpace(file.Scopes) ? "patient:write" : file.Scopes.Trim(),
                BatchSize = file.BatchSize > 0 ? file.BatchSize : 500,
                ReadPageSize = file.ReadPageSize > 0 ? file.ReadPageSize : 1000,
                MaxBatches = Math.Max(0, file.MaxBatches),
                StateDirectory = Trim(file.StateDirectory),
                SiteCode = CurrentSiteCode(),
            };

            var fromEnv = SyncOptions.SecretFromEnvironment();
            options.GatewaySecret = !string.IsNullOrWhiteSpace(fromEnv)
                ? fromEnv
                : ProtectedSecret.Unprotect(file.GatewaySecret);

            // Read from the Windows session every run, so it names whoever is
            // running the client now - not whoever first configured it.
            options.SubmittedBy = SyncOptions.CurrentOperator();

            CachedFacility known;
            if (options.SiteCode != null && file.FacilityBySite != null &&
                file.FacilityBySite.TryGetValue(options.SiteCode, out known) && known != null)
                Apply(options, known.FacilityCode, known.Name);

            return options;
        }

        /// <summary>
        /// Asks the hub which facility the open database's site code is, and puts
        /// the answer - and the subscription named after it - on the options.
        ///
        /// Every time, not once: the database can be swapped between runs, and the
        /// facility on every record comes from this. The answer is remembered per
        /// site code, and used when the hub cannot be reached - only for a dry run
        /// in practice, since a sync cannot go anywhere without the hub either.
        /// </summary>
        public static async Task<FacilityResolution> ResolveFacilityAsync(
            SyncSettings settings, SyncOptions options, CancellationToken ct, bool persist = true)
        {
            var site = options.SiteCode;
            var result = new FacilityResolution { SiteCode = site };

            if (string.IsNullOrWhiteSpace(site))
            {
                result.Message = "This database has no site code (Configurations.SITE_CODE), so the facility cannot be found.";
                return result;
            }

            CachedFacility known = null;
            if (settings.FacilityBySite != null) settings.FacilityBySite.TryGetValue(site, out known);

            FacilityLookup answer;
            if (string.IsNullOrWhiteSpace(options.IngestUrl) || string.IsNullOrWhiteSpace(options.GatewaySecret))
                answer = new FacilityLookup { Unreachable = true, Error = "the server address or secret is not set" };
            else
                using (var client = new IngestClient(options))
                using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ct))
                {
                    cts.CancelAfter(TimeSpan.FromSeconds(20));
                    try { answer = await client.LookupFacilityAsync(site, cts.Token).ConfigureAwait(false); }
                    catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                    { answer = new FacilityLookup { Unreachable = true, Error = "the hub did not answer in time" }; }
                }

            if (answer.Ok)
            {
                Apply(options, answer.FacilityCode, answer.Name);
                result.Ok = true;
                result.Source = "server";
                result.FacilityCode = answer.FacilityCode;
                result.Name = answer.Name;

                // Remembered only when it changed, so a sync does not rewrite the
                // settings file every time.
                if (known == null || known.FacilityCode != answer.FacilityCode || known.Name != answer.Name)
                {
                    settings.FacilityBySite[site] = new CachedFacility
                    {
                        FacilityCode = answer.FacilityCode, Name = answer.Name, CheckedUtc = DateTime.UtcNow,
                    };
                    if (persist)
                        try { SaveSettings(settings); } catch (Exception) { /* read-only folder: still usable this run */ }
                }
                return result;
            }

            // The hub said no - no such site, or ambiguous. Never fall back to the
            // cache then: the hub's list is the authority, and a remembered answer
            // it now rejects would file records under the wrong facility.
            if (!answer.Unreachable)
            {
                options.FacilityCode = null;
                options.Subscription = null;
                result.Message = "The hub could not identify site " + site + ": " + answer.Error;
                return result;
            }

            if (known != null && !string.IsNullOrWhiteSpace(known.FacilityCode))
            {
                Apply(options, known.FacilityCode, known.Name);
                result.Ok = true;
                result.Source = "cache";
                result.FacilityCode = known.FacilityCode;
                result.Name = known.Name;
                result.Message = "the hub could not be reached (" + answer.Error + ")";
                return result;
            }

            result.Message = "The facility for site " + site + " is not known yet, and the hub could not be reached (" +
                             answer.Error + "). Connect once so the hub can say which facility this is.";
            return result;
        }

        private static void Apply(SyncOptions options, string facilityCode, string name)
        {
            options.FacilityCode = Trim(facilityCode) == null ? null : facilityCode.Trim().ToUpperInvariant();
            options.FacilityName = name;
            // The hub's naming convention, openmrs-f0122 for F0122: a subscription
            // named that way is activated on its first sync.
            options.Subscription = SyncSettings.ConventionalSubscription(options.FacilityCode);
        }

        private static string Trim(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
