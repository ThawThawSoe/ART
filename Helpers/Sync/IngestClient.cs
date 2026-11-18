using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace OpenMRSLite.Helpers.Sync
{
    public sealed class IngestResult
    {
        public bool Ok { get; set; }
        public int StatusCode { get; set; }
        public string BatchId { get; set; }
        public int Received { get; set; }
        public string Error { get; set; }

        /// <summary>
        /// True when retrying could plausibly succeed. A malformed batch or a
        /// rejected subscription fails identically forever, so those stop the run.
        /// </summary>
        public bool Retryable { get; set; }

        /// <summary>
        /// True when the hub wrote the batch into its tables in this request,
        /// rather than queueing it. Always, for a hub with hub migration 20260929140000.
        /// </summary>
        public bool Written { get; set; }

        /// <summary>Records inserted or updated, per entity.</summary>
        public Dictionary<string, int> Applied { get; } = new Dictionary<string, int>();

        /// <summary>Records new to the hub, per entity. Empty from a hub that reports only Applied.</summary>
        public Dictionary<string, int> Inserted { get; } = new Dictionary<string, int>();

        /// <summary>Records the hub already had and replaced with this copy, per entity.</summary>
        public Dictionary<string, int> Updated { get; } = new Dictionary<string, int>();

        /// <summary>Records already on the hub whose copy there is as new - left alone.</summary>
        public Dictionary<string, int> Unchanged { get; } = new Dictionary<string, int>();

        /// <summary>
        /// Visits left out because the patient has a visit that day at another
        /// facility (hub migration 20261030100000). Empty from an older hub.
        /// </summary>
        public Dictionary<string, int> Skipped { get; } = new Dictionary<string, int>();

        /// <summary>Records the hub could not write, and why.</summary>
        public List<NotWrittenRecord> NotWritten { get; } = new List<NotWrittenRecord>();
    }

    /// <summary>A record the hub did not write - its patient is not there, or it failed.</summary>
    public sealed class NotWrittenRecord
    {
        public string Entity { get; set; }
        /// <summary>The record's source_ref: the Uuid of a visit or outcome, the ART number of a patient or HepC history.</summary>
        public string SourceRef { get; set; }
        public string ArtId { get; set; }
        public string Reason { get; set; }
    }

    /// <summary>The hub's answer to "which facility is site N".</summary>
    public sealed class FacilityLookup
    {
        public bool Ok { get; set; }
        public string FacilityCode { get; set; }
        public string Name { get; set; }
        /// <summary>Why not, when Ok is false - the hub's own reason where it gave one.</summary>
        public string Error { get; set; }
        /// <summary>True when the hub could not be reached at all, as opposed to answering "no".</summary>
        public bool Unreachable { get; set; }
    }

    /// <summary>The answer to "can this installation send to the hub".</summary>
    public sealed class ServerCheck
    {
        public bool Ok { get; set; }

        /// <summary>A word or two for the status line.</summary>
        public string Summary { get; set; }

        /// <summary>What was checked, or the hub's own reason for refusing.</summary>
        public string Detail { get; set; }
    }

    /// <summary>
    /// Posts canonical batches to the hub through the WSO2 gateway. The three
    /// headers are not optional: the hub refuses any request that did not come
    /// through the gateway with the shared secret.
    /// </summary>
    public sealed class IngestClient : IDisposable
    {
        private readonly HttpClient _http;
        private readonly SyncOptions _options;

        static IngestClient()
        {
            // The gateway is TLS 1.2 or later. .NET Framework defers to the OS
            // for apps targeting 4.7+, but a machine with old registry defaults
            // can still offer only TLS 1.0 - add 1.2 rather than replace, so a
            // newer OS default is not taken away.
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        }

        public IngestClient(SyncOptions options)
        {
            if (options == null) throw new ArgumentNullException("options");
            _options = options;

            // One client for the run. A new HttpClient per call leaks sockets.
            _http = new HttpClient();
            _http.Timeout = TimeSpan.FromSeconds(options.RequestTimeoutSeconds);
        }

        public async Task<IngestResult> PostAsync(IngestBatch batch, CancellationToken ct)
        {
            var json = JsonConvert.SerializeObject(batch, new JsonSerializerSettings
            {
                // The records are built to omit rather than null.
                NullValueHandling = NullValueHandling.Ignore,
            });

            var attempt = 0;
            IngestResult last = null;

            while (attempt < _options.MaxAttempts)
            {
                attempt++;
                ct.ThrowIfCancellationRequested();

                last = await SendOnceAsync(json, ct).ConfigureAwait(false);
                if (last.Ok || !last.Retryable) return last;

                if (attempt < _options.MaxAttempts)
                {
                    // Exponential backoff: 2, 4, 8 seconds.
                    await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)), ct).ConfigureAwait(false);
                }
            }

            return last;
        }

        private async Task<IngestResult> SendOnceAsync(string json, CancellationToken ct)
        {
            using (var request = new HttpRequestMessage(HttpMethod.Post, _options.IngestUrl))
            {
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");
                request.Headers.Add("x-wso2-gateway-secret", _options.GatewaySecret);
                request.Headers.Add("x-wso2-subscription", _options.Subscription);
                request.Headers.Add("x-wso2-scopes", _options.Scopes);

                try
                {
                    using (var response = await _http.SendAsync(request, ct).ConfigureAwait(false))
                    {
                        var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                        var code = (int)response.StatusCode;

                        if (response.IsSuccessStatusCode)
                        {
                            JObject ok = null;
                            try { ok = JObject.Parse(body); }
                            catch (JsonException) { }

                            var result = new IngestResult
                            {
                                Ok = true,
                                StatusCode = code,
                                BatchId = ok == null ? null : (string)ok["batchId"],
                                Received = ok == null ? 0 : (int?)ok["received"] ?? 0,
                            };
                            // What was written, from a hub that writes Lite batches
                            // directly. Since hub migration 20260929150000 the route
                            // answers inserted and updated separately; the earlier
                            // shape (20260929140000) has them summed as applied.
                            var split = ok != null && (ok["inserted"] is JObject || ok["updated"] is JObject);
                            if (ok != null && (split || ok["applied"] is JObject))
                            {
                                result.Written = true;
                                if (split)
                                {
                                    Counts(ok["inserted"], result.Inserted);
                                    Counts(ok["updated"], result.Updated);
                                    Counts(ok["inserted"], result.Applied);
                                    Counts(ok["updated"], result.Applied);
                                }
                                else
                                {
                                    Counts(ok["applied"], result.Applied);
                                }
                                Counts(ok["unchanged"], result.Unchanged);
                                Counts(ok["skipped"], result.Skipped);
                                if (ok["notWritten"] is JArray)
                                    foreach (var n in (JArray)ok["notWritten"])
                                        result.NotWritten.Add(new NotWrittenRecord
                                        {
                                            Entity = (string)n["entity"],
                                            SourceRef = (string)n["source_ref"],
                                            ArtId = (string)n["art_id"],
                                            Reason = (string)n["reason"],
                                        });
                            }
                            return result;
                        }

                        return new IngestResult
                        {
                            Ok = false,
                            StatusCode = code,
                            Error = Describe(response.StatusCode, body),
                            // 5xx may pass later; 4xx is this client's bug or a
                            // subscription problem and will not.
                            Retryable = code >= 500,
                        };
                    }
                }
                catch (TaskCanceledException) when (!ct.IsCancellationRequested)
                {
                    return new IngestResult { Ok = false, Error = "Request timed out.", Retryable = true };
                }
                catch (HttpRequestException e)
                {
                    var reason = e.InnerException != null ? e.InnerException.Message : e.Message;
                    return new IngestResult { Ok = false, Error = "Network error: " + reason, Retryable = true };
                }
            }
        }

        /// <summary>
        /// Checks that the hub is reachable and accepts this installation - the
        /// secret, the subscription and the facility - without storing anything.
        ///
        /// The hub has no authenticated health endpoint, so this sends the one
        /// batch it is guaranteed to refuse before writing: a single record with
        /// no ART number. The hub checks the secret, the subscription and the
        /// facility first, then stops at the ART number with a 422 - so that
        /// particular 422 means every check this client can fail has passed.
        ///
        /// One side effect, identical to what the first real sync would do: a
        /// subscription the hub has never seen is registered on the spot.
        ///
        /// Single attempt, no retries - a person is waiting on the answer.
        /// </summary>
        public async Task<ServerCheck> TestAsync(CancellationToken ct)
        {
            var probe = new IngestBatch
            {
                source = "lite",
                sourceRef = "openmrs-lite:connection-test",
                submittedBy = _options.SubmittedBy,
                records = new List<IngestRecord>
                {
                    new IngestRecord
                    {
                        entity = SyncEntities.Patient,
                        payload = new Dictionary<string, object>
                        {
                            { "source_ref", "connection-test" },
                            { "facility_code", _options.FacilityCode },
                        },
                    },
                },
            };

            var json = JsonConvert.SerializeObject(probe);
            var started = DateTime.UtcNow;
            var result = await SendOnceAsync(json, ct).ConfigureAwait(false);
            var ms = (int)(DateTime.UtcNow - started).TotalMilliseconds;

            if (result.StatusCode == 422 && result.Error != null &&
                result.Error.IndexOf("ART number", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return new ServerCheck
                {
                    Ok = true,
                    Summary = "Connected",
                    Detail = "The hub accepted this installation's secret, subscription (" + _options.Subscription +
                             ") and facility (" + _options.FacilityCode + "). Responded in " + ms + " ms.",
                };
            }

            if (result.StatusCode == 0)
                return new ServerCheck
                {
                    Summary = "Unreachable",
                    Detail = result.Error.TrimEnd('.') + ". Check the server address and that the hub is running.",
                };

            if (result.StatusCode == 404)
                return new ServerCheck { Summary = "Wrong address", Detail = "The server answered, but there is no ingest route at " + _options.IngestUrl + "." };

            if (result.Ok)
                // The hub stored a record it should have refused. Not an error in
                // this client, but not a hub this client knows how to talk to.
                return new ServerCheck { Summary = "Unexpected response", Detail = "The server accepted a test record with no ART number (HTTP " + result.StatusCode + "). It may be a different version of the hub." };

            string summary;
            switch (result.StatusCode)
            {
                case 401: summary = "Secret rejected"; break;
                case 403: summary = "Not authorised"; break;
                case 503: summary = "Hub not accepting data"; break;
                default: summary = "Error (HTTP " + result.StatusCode + ")"; break;
            }
            return new ServerCheck { Summary = summary, Detail = result.Error };
        }

        /// <summary>
        /// Asks the hub which facility has this site number
        /// (GET .../gateway/facility?site_code=N), so the facility is taken from
        /// the database being synced rather than typed and left stale.
        ///
        /// The address is the ingest URL with its last segment, "ingest", made
        /// "facility" - the two routes sit side by side on the hub.
        /// </summary>
        /// <summary>
        /// The site number as the hub stores it: without leading zeros. Lite
        /// installations write it padded ("088"), the hub's facility list does not
        /// ("88"), and the hub compares text - so sites 1-96 were never found.
        /// Anything that is not all digits is sent as it is.
        /// </summary>
        public static string HubSiteCode(string siteCode)
        {
            var value = (siteCode ?? "").Trim();
            if (value.Length == 0 || !value.All(c => c >= '0' && c <= '9')) return value;
            var trimmed = value.TrimStart('0');
            return trimmed.Length == 0 ? "0" : trimmed;
        }

        public async Task<FacilityLookup> LookupFacilityAsync(string siteCode, CancellationToken ct)
        {
            var url = FacilityLookupUrl(_options.IngestUrl);
            if (url == null)
                return new FacilityLookup { Error = "The ingest URL does not end in /ingest, so the facility lookup address cannot be derived from it." };

            using (var request = new HttpRequestMessage(HttpMethod.Get,
                url + "?site_code=" + Uri.EscapeDataString(HubSiteCode(siteCode))))
            {
                request.Headers.Add("x-wso2-gateway-secret", _options.GatewaySecret);
                // The gateway check wants a subscription named. Which one does not
                // matter for a lookup - nothing is attributed to it.
                request.Headers.Add("x-wso2-subscription",
                    string.IsNullOrWhiteSpace(_options.Subscription) ? "openmrs-lite-lookup" : _options.Subscription);
                request.Headers.Add("x-wso2-scopes", _options.Scopes);

                try
                {
                    using (var response = await _http.SendAsync(request, ct).ConfigureAwait(false))
                    {
                        var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                        if (response.IsSuccessStatusCode)
                        {
                            Dictionary<string, object> ok = null;
                            try { ok = JsonConvert.DeserializeObject<Dictionary<string, object>>(body); }
                            catch (JsonException) { }
                            var code = ok != null && ok.ContainsKey("facilityCode") ? Convert.ToString(ok["facilityCode"]) : null;
                            if (string.IsNullOrWhiteSpace(code))
                                return new FacilityLookup { Error = "The hub answered, but without a facility code." };
                            return new FacilityLookup
                            {
                                Ok = true,
                                FacilityCode = code.Trim().ToUpperInvariant(),
                                Name = ok.ContainsKey("name") ? Convert.ToString(ok["name"]) : null,
                            };
                        }

                        if ((int)response.StatusCode == 404 && body.IndexOf("site code", StringComparison.OrdinalIgnoreCase) < 0)
                            return new FacilityLookup { Error = "This hub has no facility lookup (" + url + "). Update the hub." };

                        return new FacilityLookup { Error = Describe(response.StatusCode, body) };
                    }
                }
                catch (TaskCanceledException) when (!ct.IsCancellationRequested)
                {
                    return new FacilityLookup { Unreachable = true, Error = "The hub did not answer in time." };
                }
                catch (HttpRequestException e)
                {
                    var reason = e.InnerException != null ? e.InnerException.Message : e.Message;
                    return new FacilityLookup { Unreachable = true, Error = "Network error: " + reason };
                }
            }
        }

        /// <summary>Adds a {"entity": n} object's counts into <paramref name="into"/>. Anything else adds nothing.</summary>
        private static void Counts(JToken counts, Dictionary<string, int> into)
        {
            var obj = counts as JObject;
            if (obj == null) return;
            foreach (var p in obj.Properties())
            {
                int existing;
                into.TryGetValue(p.Name, out existing);
                into[p.Name] = existing + ((int?)p.Value ?? 0);
            }
        }

        private static string FacilityLookupUrl(string ingestUrl)
        {
            if (string.IsNullOrWhiteSpace(ingestUrl)) return null;
            var u = ingestUrl.Trim().TrimEnd('/');
            const string tail = "/ingest";
            return u.EndsWith(tail, StringComparison.OrdinalIgnoreCase)
                ? u.Substring(0, u.Length - tail.Length) + "/facility"
                : null;
        }

        /// <summary>The common refusals, with a sentence saying what to do.</summary>
        private static string Describe(HttpStatusCode status, string body)
        {
            body = Readable(body);
            switch ((int)status)
            {
                case 401:
                    return "Rejected: the gateway secret did not match. Check " + SyncOptions.SecretEnvVar + ". " + body;
                case 403:
                    return "Rejected: the subscription is unknown, disabled, or lacks patient:write. " + body;
                case 422:
                    return "The hub rejected the batch shape. This is a mapping bug, not a setting. " + body;
                case 503:
                    return "The hub has no gateway secret configured, so ingest is closed. " + body;
                default:
                    return status + ": " + body;
            }
        }

        /// <summary>
        /// The hub answers refusals as JSON with error, detail and hint. Shown to
        /// a person, those read as sentences; the raw JSON does not. Anything
        /// else - an HTML error page from a proxy, say - is passed through, cut
        /// short so it cannot flood the dialog.
        /// </summary>
        private static string Readable(string body)
        {
            if (string.IsNullOrWhiteSpace(body)) return "";
            try
            {
                var obj = JsonConvert.DeserializeObject<Dictionary<string, object>>(body);
                if (obj != null && obj.ContainsKey("error"))
                {
                    var parts = new List<string> { Convert.ToString(obj["error"]) };
                    object detail, hint;
                    if (obj.TryGetValue("detail", out detail) && detail is string) parts.Add((string)detail);
                    if (obj.TryGetValue("hint", out hint) && hint is string) parts.Add((string)hint);
                    return string.Join(" ", parts);
                }
            }
            catch (JsonException) { }

            return body.Length > 300 ? body.Substring(0, 300) + "..." : body;
        }

        public void Dispose()
        {
            _http.Dispose();
        }
    }
}
