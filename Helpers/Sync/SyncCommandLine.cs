using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using NLog;
using OpenMRSLite.DAL;

namespace OpenMRSLite.Helpers.Sync
{
    /// <summary>
    /// The headless twin of the Sync Data dialog - what HubSync.Cli is to
    /// HubSync's window, and what Task Scheduler should call:
    ///
    ///   OpenMRSLite.exe --hubsync test       check the hub accepts these settings
    ///   OpenMRSLite.exe --hubsync dry-run    read and map everything, send nothing
    ///   OpenMRSLite.exe --hubsync sync       read, map and send
    ///
    ///   options: --max-batches n    stop after n batches (first runs, testing)
    ///            --db path          a database other than the configured one
    ///
    /// Exit code 0 on success, 1 on failure, 2 when the settings are incomplete,
    /// so a scheduled task's history says which runs need looking at.
    ///
    /// Same settings file, same secret, same watermark as the dialog, so a run
    /// from either continues from wherever the other stopped. Output goes to the
    /// console it was started from, if any, and always to events.txt.
    /// </summary>
    public static class SyncCommandLine
    {
        public const string Flag = "--hubsync";

        private static readonly Logger logger = LogManager.GetCurrentClassLogger();

        /// <summary>True when the arguments ask for a headless sync.</summary>
        public static bool IsRequested(string[] args)
        {
            return args != null && args.Length > 0 &&
                   string.Equals(args[0], Flag, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>The --db value, if given, for the startup code to open.</summary>
        public static string DatabaseArgument(string[] args)
        {
            return ArgValue(args, "--db");
        }

        public static string Usage
        {
            get
            {
                return "usage: OpenMRSLite.exe " + Flag + " <test|dry-run|sync> [--max-batches <n>] [--db <path>]" +
                       Environment.NewLine + Environment.NewLine +
                       "  Settings are read from " + SyncConfig.SettingsPath + "." + Environment.NewLine +
                       "  The gateway secret is the one stored in Sync Settings, or " + SyncOptions.SecretEnvVar + ".";
            }
        }

        /// <summary>Runs the command and returns the process exit code.</summary>
        public static int Run(string[] args)
        {
            AttachParentConsole();

            var command = args.Length > 1 ? args[1].ToLowerInvariant() : "help";
            if (command == "help" || command == "--help" || command == "-h" || command == "/?")
            {
                Out(Usage);
                return 0;
            }

            SyncSettings settings;
            SyncOptions options;
            try
            {
                settings = SyncConfig.LoadSettings();
                if (settings.LoadProblem != null) { Err(settings.LoadProblem); return 2; }
                options = SyncConfig.ToOptions(settings);
            }
            catch (Exception ex)
            {
                Err("Could not read " + SyncConfig.SettingsPath + ": " + ex.Message);
                return 2;
            }

            int cap;
            var capArg = ArgValue(args, "--max-batches");
            if (capArg != null && int.TryParse(capArg, out cap)) options.MaxBatches = cap;

            try
            {
                // Off the UI thread, and synchronously waited: this is the whole
                // process in headless mode, and every await below is
                // ConfigureAwait(false), so nothing needs the dispatcher.
                return Task.Run(async () =>
                {
                    // Which facility this database is, from the hub, before
                    // anything else - every record is filed under it. A dry run
                    // may use the last known answer when the hub is unreachable;
                    // a sync or a test needs the hub's answer now.
                    var resolved = await SyncConfig.ResolveFacilityAsync(settings, options, CancellationToken.None)
                                                   .ConfigureAwait(false);
                    Out("OpenMRS Lite sync: " + command + ", database " + GlobalConst.LocalDbPath);
                    if (!resolved.Ok) { Err("Facility: " + resolved.Message); return 2; }
                    if (command != "dry-run" && resolved.Source != "server")
                    {
                        Err("Facility: the hub could not confirm it just now (" + resolved.Message + ").");
                        return 1;
                    }
                    Out("Facility: " + resolved.Describe() + ", subscription " + options.Subscription);
                    return await RunAsync(command, options).ConfigureAwait(false);
                }).GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Headless sync failed.");
                Err("FAILED: " + ex.Message);
                return 1;
            }
        }

        private static async Task<int> RunAsync(string command, SyncOptions options)
        {
            switch (command)
            {
                case "test":
                {
                    var invalid = options.Validate(requireGateway: true);
                    if (invalid != null) { Err("Not ready: " + invalid); return 2; }

                    ServerCheck check;
                    using (var client = new IngestClient(options))
                    using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30)))
                        check = await client.TestAsync(cts.Token).ConfigureAwait(false);

                    (check.Ok ? (Action<string>)Out : Err)("Hub: " + check.Summary + ". " + check.Detail);
                    return check.Ok ? 0 : 1;
                }

                case "dry-run":
                case "sync":
                {
                    var dry = command == "dry-run";
                    var engine = new SyncEngine(options, new LiteSourceAdapter(options.FacilityCode), Out);
                    var report = await engine.RunAsync(dry, CancellationToken.None).ConfigureAwait(false);

                    Out("");
                    Out((dry ? "Would send " : "Sent ") + report.RecordsSent + " record(s) in " +
                        report.BatchesSent + " batch(es). Read from source: " + report.DescribeCounts() + ".");
                    foreach (var line in report.DescribeWritten()) Out(line);

                    if (report.Unmapped.Count > 0)
                    {
                        Out("Coded values with no hub equivalent (left unset, not guessed):");
                        foreach (var u in report.Unmapped) Out("  - " + u);
                    }

                    if (report.Notes.Count > 0)
                    {
                        Out("Worth knowing about this run:");
                        foreach (var n in report.Notes) Out("  - " + n);
                    }

                    // Repeated at the end as well as live: on a full sync the live
                    // lines scroll away, and this is the list somebody acts on.
                    if (report.RejectedArtIds.Count > 0)
                    {
                        var held = 0;
                        foreach (var kv in report.RejectedArtIds) held += kv.Value;
                        Out("NOT SENT - " + report.RejectedArtIds.Count + " malformed ART number(s), " +
                            held + " record(s) held back:");
                        foreach (var kv in report.RejectedArtIds)
                            Out("  - " + kv.Key + "  ->  " + ArtNumber.Explain(kv.Key) + "  (" + kv.Value + " record(s))");
                        Out("  Expected " + ArtNumber.Expected + ".");
                    }

                    if (report.DuplicateArtIds.Count > 0)
                    {
                        var held = 0;
                        foreach (var kv in report.DuplicateArtIds) held += kv.Value;
                        Out("NOT SENT - " + report.DuplicateArtIds.Count + " ART number(s) used by more than one " +
                            "patient, " + held + " record(s) held back:");
                        foreach (var kv in report.DuplicateArtIds)
                            Out("  - " + kv.Key + "  (" + kv.Value + " record(s))");
                        Out("  Give each patient their own ART number in the white card; they sync once it is unique.");
                    }

                    var heldPatients = report.DescribeHeldPatients();
                    if (heldPatients.Count > 0)
                    {
                        Out("Patients not sent (PatientId):");
                        foreach (var line in heldPatients) Out("  " + line);
                    }

                    // The same patient report as the Sync Data window, beside the
                    // database here: a headless run has no Documents to speak of.
                    if (!dry)
                    {
                        try
                        {
                            var result = SyncPatientReport.Build(LocalDb.Instance.db,
                                engine.CurrentWatermark().Position(SyncEntities.Patient), report.NotWritten);
                            var folder = Path.Combine(Path.GetDirectoryName(GlobalConst.LocalDbPath), "Sync Reports");
                            Out("Patients: " + result.Total + " in total, " + result.Imported + " imported to the server, " +
                                result.NotSynced.Count + " not synced.");
                            foreach (var kv in result.ByReason()) Out("  " + kv.Key + ": " + kv.Value);
                            Out("Patient report: " + SyncPatientReport.Write(result, report, options, folder));
                        }
                        catch (Exception ex)
                        {
                            Err("The patient report could not be written: " + ex.Message);
                        }
                    }

                    if (report.HitBatchCap)
                        Out("Stopped at the batch cap. The watermark did not advance, so these records are " +
                            "read again on the next run.");

                    if (!report.Succeeded)
                    {
                        Err("Stopped: " + report.StoppedBecause);
                        // Settings problems are caught before anything is read.
                        return report.RecordsSent == 0 && report.BatchesSent == 0 &&
                               options.Validate(requireGateway: !dry) != null ? 2 : 1;
                    }

                    Out(dry ? "Dry run complete." : "Done.");
                    return 0;
                }

                default:
                    Err("Unknown command: " + command);
                    Err(Usage);
                    return 2;
            }
        }

        private static void Out(string line)
        {
            logger.Info(line);
            try { Console.Out.WriteLine(line); } catch (Exception) { }
        }

        private static void Err(string line)
        {
            logger.Warn(line);
            try { Console.Error.WriteLine(line); } catch (Exception) { }
        }

        private static string ArgValue(IList<string> args, string name)
        {
            for (var i = 0; i < args.Count - 1; i++)
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return null;
        }

        // A WPF executable has no console of its own. Attaching to the one it was
        // started from lets `OpenMRSLite.exe --hubsync test` print in a command
        // prompt; under Task Scheduler there is none, and output goes to
        // events.txt only.
        private const int AttachParentProcess = -1;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AttachConsole(int processId);

        private static void AttachParentConsole()
        {
            try
            {
                if (!AttachConsole(AttachParentProcess)) return;
                var stdout = new System.IO.StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true };
                var stderr = new System.IO.StreamWriter(Console.OpenStandardError()) { AutoFlush = true };
                Console.SetOut(stdout);
                Console.SetError(stderr);
                Console.WriteLine();
            }
            catch (Exception) { }
        }
    }
}
