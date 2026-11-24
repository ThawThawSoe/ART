using NLog;
using OpenMRSLite.Models.Local;
using SQLite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OpenMRSLite.Helpers.Import
{
    /// <summary>What an import did, for the message shown at the end.</summary>
    public sealed class LiteImportResult
    {
        public int Patients { get; set; }
        public int SkippedExisting { get; set; }
        public int Visits { get; set; }
        public int Outcomes { get; set; }
        public int ArtHistories { get; set; }
        public int FamilyMembers { get; set; }
        public int LabResults { get; set; }
        public int HepC { get; set; }
        public int Sites { get; set; }
        public int Items { get; set; }
        public int Settings { get; set; }
        public List<string> SkippedArtIds { get; set; } = new List<string>();

        /// <summary>Set when this database took the file's site, because it had no patients of its own.</summary>
        public string SiteTaken { get; set; }

        public string Describe()
        {
            var sb = new StringBuilder();
            if (SiteTaken != null)
            {
                sb.AppendLine("This database is now " + SiteTaken + ", the site of the imported file.");
                sb.AppendLine();
            }
            sb.AppendLine(Patients + " patient(s) imported, with:");
            sb.AppendLine("  " + Visits + " visit(s)");
            sb.AppendLine("  " + Outcomes + " outcome(s)");
            sb.AppendLine("  " + ArtHistories + " ART history record(s)");
            sb.AppendLine("  " + FamilyMembers + " family member(s)");
            sb.AppendLine("  " + LabResults + " lab result(s)");
            sb.AppendLine("  " + HepC + " hepatitis C record(s)");
            if (Sites > 0) sb.AppendLine(Sites + " site(s) added.");
            if (Items > 0) sb.AppendLine(Items + " stock item(s) added.");
            if (Settings > 0) sb.AppendLine(Settings + " setting(s) taken from the imported file.");
            if (SkippedExisting > 0)
            {
                sb.AppendLine();
                sb.AppendLine(SkippedExisting + " patient(s) were already in this database (same ART number) " +
                              "and were not imported again" +
                              (SkippedArtIds.Count > 0 ? ": " + string.Join(", ", SkippedArtIds.Take(10)) +
                               (SkippedArtIds.Count > 10 ? ", ..." : "") : "") + ".");
            }
            return sb.ToString().TrimEnd();
        }
    }

    /// <summary>What a file holds and what this database holds, looked at before importing.</summary>
    public sealed class LiteImportCheck
    {
        public int SourcePatients { get; set; }
        public string SourceSiteName { get; set; }
        public string SourceSiteCode { get; set; }
        public int TargetPatients { get; set; }
        public string TargetSiteName { get; set; }
        public string TargetSiteCode { get; set; }

        /// <summary>Why the file cannot be imported at all, or null.</summary>
        public string Problem { get; set; }

        /// <summary>
        /// True when this database already holds patients of a different site. The
        /// imported patients would be filed under this database's site - and synced
        /// as that facility - so the operator is asked first.
        /// </summary>
        public bool DifferentSite
        {
            get
            {
                return TargetPatients > 0 && !string.IsNullOrWhiteSpace(SourceSiteCode) &&
                       !string.IsNullOrWhiteSpace(TargetSiteCode) &&
                       !string.Equals(SourceSiteCode.Trim(), TargetSiteCode.Trim(), StringComparison.OrdinalIgnoreCase);
            }
        }

        public static string Site(string name, string code)
        {
            return (string.IsNullOrWhiteSpace(name) ? "(no site name)" : name.Trim()) +
                   (string.IsNullOrWhiteSpace(code) ? "" : " (site " + code.Trim() + ")");
        }
    }

    /// <summary>
    /// Adds every record from another OpenMRS Lite database - a local_v3.db3 from
    /// the previous version, or a local_v5.db3 - into the database this
    /// installation has open.
    ///
    /// What the old in-dialog import got wrong, and this does not:
    ///
    ///  * It inserted the source's settings rows. Configurations is keyed on the
    ///    setting's name, so into any database that already had a SITE_NAME -
    ///    every v5 database, since the site is set on first start - the very first
    ///    insert failed with a constraint error. The import runs in one
    ///    transaction on a background task with no error handling, so the whole
    ///    import was rolled back and nothing was said. A setting is now taken from
    ///    the file only where this database has none.
    ///  * It re-read every related table once per patient, which is quadratic.
    ///    Each table is now read once and grouped.
    ///  * Importing the same file twice doubled every patient. A patient whose ART
    ///    number is already here is skipped and listed.
    ///  * Sites and stock items were not copied. They are now, where missing.
    ///  * A file with no patients was "imported": nothing came in, but its
    ///    settings did - so a new database took the site of an empty (or damaged)
    ///    file, and every later import was filed under that site. Such a file is
    ///    now refused and changes nothing.
    ///  * A new database kept whatever site it had, so the patients of the file
    ///    imported into it showed - and would sync - as another facility. A
    ///    database with no patients of its own now takes the file's site.
    ///
    /// The source is opened read-only, so it cannot be changed or, for a
    /// mistyped path, created. A local_v3.db3 simply lacks the v5 columns; those
    /// take their defaults - a new Uuid for each visit and outcome - and the
    /// change-stamp triggers set LastUpdated on every row as it lands, so
    /// imported records are picked up by the next sync.
    ///
    /// All or nothing: one transaction, so a failure part-way leaves this
    /// database exactly as it was.
    /// </summary>
    public sealed class LiteDbImporter
    {
        private static readonly Logger logger = LogManager.GetCurrentClassLogger();

        // Per-installation identity; importing it would make two databases one
        // for sync purposes.
        private static readonly HashSet<string> NeverImportedSettings =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "DB_ID" };

        // Which facility a database is. Taken from the file when this database has
        // no patients of its own; otherwise this database's own are kept.
        private static readonly HashSet<string> SiteSettings =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "SITE_NAME", "SITE_CODE", "MULTI_SITE" };

        private readonly SQLiteConnection _target;

        public LiteDbImporter(SQLiteConnection target)
        {
            _target = target;
        }

        /// <summary>
        /// What importing this file would mean, without changing anything: its
        /// patients and site, and this database's. Problem is set when the file
        /// cannot be imported.
        /// </summary>
        public LiteImportCheck Check(string sourcePath)
        {
            var check = new LiteImportCheck
            {
                TargetPatients = _target.ExecuteScalar<int>("SELECT COUNT(*) FROM Patients"),
                TargetSiteName = Setting(_target, "SITE_NAME"),
                TargetSiteCode = Setting(_target, "SITE_CODE"),
            };

            using (var source = new SQLiteConnection(sourcePath, SQLiteOpenFlags.ReadOnly))
            {
                if (!HasTable(source, "Patients"))
                {
                    check.Problem = "This file is not an OpenMRS Lite database: it has no Patients table.";
                    return check;
                }

                check.SourcePatients = source.ExecuteScalar<int>("SELECT COUNT(*) FROM Patients");
                if (HasTable(source, "Configurations"))
                {
                    check.SourceSiteName = Setting(source, "SITE_NAME");
                    check.SourceSiteCode = Setting(source, "SITE_CODE");
                }

                if (check.SourcePatients == 0)
                {
                    var damage = HeaderMismatch(source, sourcePath);
                    check.Problem =
                        "This file has no patients, so there is nothing to import" +
                        (string.IsNullOrWhiteSpace(check.SourceSiteName) ? "" :
                            " (its settings say " + LiteImportCheck.Site(check.SourceSiteName, check.SourceSiteCode) + ")") +
                        "." + (damage == null ? "" : "\n\n" + damage) +
                        "\n\nNothing was changed. Use a copy of the database that has the patients.";
                }
            }
            return check;
        }

        /// <summary>
        /// Explains a file larger than its own header says it is - the sign of an
        /// empty database written over the start of a full one, which leaves the
        /// records in the file but out of SQLite's reach. Null when they agree.
        /// </summary>
        private static string HeaderMismatch(SQLiteConnection source, string path)
        {
            try
            {
                var pages = source.ExecuteScalar<long>("PRAGMA page_count");
                var pageSize = source.ExecuteScalar<long>("PRAGMA page_size");
                var length = new System.IO.FileInfo(path).Length;
                if (pageSize <= 0 || length <= (pages + 1) * pageSize) return null;
                return "The file also looks damaged: it is " + (length / 1024 / 1024.0).ToString("0.0") +
                       " MB, but its header says the database is only " + pages + " page(s) (" +
                       (pages * pageSize / 1024) + " KB), so SQLite cannot see the rest. That usually means an " +
                       "empty database was copied over the start of this one. The records may still be in the " +
                       "file, but they cannot be imported from it as it is.";
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static string Setting(SQLiteConnection db, string name)
        {
            try
            {
                return db.ExecuteScalar<string>("SELECT ConfigValue FROM Configurations WHERE ConfigName = ?", name);
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <param name="sourcePath">The database file to import from.</param>
        /// <param name="siteName">For multi-site installations, the site the patients belong to; else null.</param>
        /// <param name="progress">Called with (done, total) patients. May be null.</param>
        public LiteImportResult Import(string sourcePath, string siteName, Action<int, int> progress)
        {
            var result = new LiteImportResult();

            using (var source = new SQLiteConnection(sourcePath, SQLiteOpenFlags.ReadOnly))
            {
                if (!HasTable(source, "Patients"))
                    throw new InvalidOperationException(
                        "This file is not an OpenMRS Lite database: it has no Patients table.");

                var patients = source.Table<PatientModel>().ToList();

                // Refused before anything is written - settings included. An empty
                // file used to hand a new database its site and nothing else.
                if (patients.Count == 0)
                {
                    var check = Check(sourcePath);
                    throw new InvalidOperationException(check.Problem ?? "This file has no patients.");
                }

                // A database with no patients of its own takes the file's site.
                var takeSite = _target.ExecuteScalar<int>("SELECT COUNT(*) FROM Patients") == 0;

                var visits = ByPatient(ReadAll<VisitModel>(source, "Visits"), v => v.PatientId);
                var outcomes = ByPatient(ReadAll<OutcomeModel>(source, "Outcomes"), o => o.PatientId);
                var histories = ByPatient(ReadAll<ArtHistoryModel>(source, "ARTHistories"), h => h.PatientId);
                var families = ByPatient(ReadAll<FamilyHistoryModel>(source, "FamilyHistories"), f => f.PatientId);
                var labs = ByPatient(ReadAll<LabHistoryModel>(source, "LabHistories"), l => l.PatientId);
                var hepc = ByPatient(ReadAll<HepCModel>(source, "HepCHistories"), h => h.PatientId);
                var settings = ReadAll<ConfigurationModel>(source, "Configurations");
                var sites = ReadAll<LocationModel>(source, "location");
                //var items = ReadAll<ItemsModel>(source, "Items");

                // ART numbers already here, and the Uuids already here - so a
                // v5 file carrying Uuids cannot collide with records this database
                // holds (the collision repair would otherwise re-mint them on the
                // next start, and the hub would see two different records).
                var existingArtIds = new HashSet<string>(
                    _target.Table<PatientModel>().ToList()
                           .Where(p => !string.IsNullOrWhiteSpace(p.ArtId))
                           .Select(p => p.ArtId.Trim()),
                    StringComparer.OrdinalIgnoreCase);
                var existingUuids = new HashSet<Guid>(
                    _target.Table<VisitModel>().ToList().Select(v => v.Uuid)
                           .Concat(_target.Table<OutcomeModel>().ToList().Select(o => o.Uuid)));

                _target.RunInTransaction(() =>
                {
                    ImportSettings(settings, takeSite, result);
                    ImportSites(sites, result);
                    //ImportItems(items, result);

                    var done = 0;
                    foreach (var pt in patients)
                    {
                        done++;
                        if (progress != null) progress(done, patients.Count);
                        if (!pt.PatientId.HasValue) continue;

                        var oldId = pt.PatientId.Value;
                        var artId = string.IsNullOrWhiteSpace(pt.ArtId) ? null : pt.ArtId.Trim();
                        if (artId != null && existingArtIds.Contains(artId))
                        {
                            result.SkippedExisting++;
                            result.SkippedArtIds.Add(artId);
                            continue;
                        }

                        pt.PatientId = null;
                        pt.LastUpdated = null;
                        if (GlobalConst.MultipleSite && !string.IsNullOrEmpty(siteName))
                            pt.SiteName = siteName;
                        _target.Insert(pt);
                        var newId = pt.PatientId.Value;
                        // Not added to existingArtIds: two patients sharing a
                        // number inside the file are both imported, as before -
                        // skipping the second would drop its visits over a data
                        // entry problem this import did not create.
                        result.Patients++;

                        foreach (var v in For(visits, oldId))
                        {
                            v.VisitID = null;
                            v.PatientId = newId;
                            v.LastUpdated = null;
                            v.Uuid = FreshIfTaken(v.Uuid, existingUuids);
                            _target.Insert(v);
                            result.Visits++;
                        }

                        foreach (var o in For(outcomes, oldId))
                        {
                            o.OutcomeId = null;
                            o.PatientId = newId;
                            o.LastUpdated = null;
                            o.Uuid = FreshIfTaken(o.Uuid, existingUuids);
                            _target.Insert(o);
                            result.Outcomes++;
                        }

                        foreach (var h in For(histories, oldId))
                        {
                            h.ArtHistoryId = null;
                            h.PatientId = newId;
                            _target.Insert(h);
                            result.ArtHistories++;
                        }

                        foreach (var f in For(families, oldId))
                        {
                            f.FamilyId = null;
                            f.PatientId = newId;
                            _target.Insert(f);
                            result.FamilyMembers++;
                        }

                        foreach (var l in For(labs, oldId))
                        {
                            l.LabHistoryId = null;
                            l.PatientId = newId;
                            _target.Insert(l);
                            result.LabResults++;
                        }

                        foreach (var h in For(hepc, oldId))
                        {
                            h.Id = null;
                            h.PatientId = newId;
                            _target.Insert(h);
                            result.HepC++;
                        }
                    }
                });
            }

            logger.Info("Imported " + sourcePath + ": " + result.Describe().Replace(Environment.NewLine, " "));
            return result;
        }

        /// <summary>
        /// A setting only where this database has none - except the site, which a
        /// database with no patients of its own takes from the file (takeSite): its
        /// site until now described no records, and the file's describes every
        /// record about to arrive.
        /// </summary>
        private void ImportSettings(List<ConfigurationModel> settings, bool takeSite, LiteImportResult result)
        {
            var have = _target.Table<ConfigurationModel>().ToList()
                              .Where(c => !string.IsNullOrWhiteSpace(c.ConfigName))
                              .GroupBy(c => c.ConfigName, StringComparer.OrdinalIgnoreCase)
                              .ToDictionary(g => g.Key, g => g.First().ConfigValue, StringComparer.OrdinalIgnoreCase);

            var siteChanged = false;
            foreach (var cf in settings)
            {
                if (string.IsNullOrWhiteSpace(cf.ConfigName) || NeverImportedSettings.Contains(cf.ConfigName)) continue;

                string current;
                var exists = have.TryGetValue(cf.ConfigName, out current);
                if (exists && !(takeSite && SiteSettings.Contains(cf.ConfigName))) continue;
                if (exists && string.Equals(current, cf.ConfigValue, StringComparison.Ordinal)) continue;

                _target.InsertOrReplace(cf);
                have[cf.ConfigName] = cf.ConfigValue;
                result.Settings++;
                if (SiteSettings.Contains(cf.ConfigName)) siteChanged = true;
            }

            if (siteChanged)
            {
                string name, code;
                have.TryGetValue("SITE_NAME", out name);
                have.TryGetValue("SITE_CODE", out code);
                if (!string.IsNullOrWhiteSpace(name) || !string.IsNullOrWhiteSpace(code))
                    result.SiteTaken = LiteImportCheck.Site(name, code);
            }
        }

        private void ImportSites(List<LocationModel> sites, LiteImportResult result)
        {
            var have = new HashSet<string>(
                _target.Table<LocationModel>().ToList().Select(s => (s.Name ?? "").Trim()),
                StringComparer.OrdinalIgnoreCase);

            foreach (var site in sites)
            {
                var name = (site.Name ?? "").Trim();
                if (name.Length == 0 || have.Contains(name)) continue;
                site.SiteId = null;
                _target.Insert(site);
                have.Add(name);
                result.Sites++;
            }
        }

       

        private static Guid FreshIfTaken(Guid uuid, HashSet<Guid> taken)
        {
            if (uuid == Guid.Empty || taken.Contains(uuid)) uuid = Guid.NewGuid();
            taken.Add(uuid);
            return uuid;
        }

        /// <summary>
        /// Every row of a table, or none if the file predates it. Old databases do
        /// not all have every table, and a missing one is nothing to import rather
        /// than a reason to fail the whole import.
        /// </summary>
        private static List<T> ReadAll<T>(SQLiteConnection source, string table) where T : new()
        {
            return HasTable(source, table) ? source.Query<T>("SELECT * FROM \"" + table + "\"") : new List<T>();
        }

        private static bool HasTable(SQLiteConnection db, string table)
        {
            return db.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = ?", table) > 0;
        }

        private static Dictionary<int, List<T>> ByPatient<T>(List<T> rows, Func<T, int> key)
        {
            return rows.GroupBy(key).ToDictionary(g => g.Key, g => g.ToList());
        }

        private static List<T> For<T>(Dictionary<int, List<T>> map, int patientId)
        {
            List<T> rows;
            return map.TryGetValue(patientId, out rows) ? rows : new List<T>();
        }
    }
}
