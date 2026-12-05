using NLog;
using OpenMRSLite.Dialogs;
using OpenMRSLite.Helpers;
using OpenMRSLite.Models.Local;
using RestSharp.Extensions;
using SQLite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Documents;
using System.Xml;

namespace OpenMRSLite.DAL
{
    public class LocalDb
    {
        public SQLiteConnection db;

        static string PSiteName = "";
        static string PSiteCode = "";
        static string PState = "";
        static string PTowhship = "";
        static string PSSRName = "";
        private LocalDb()
        {
            db = new SQLiteConnection(GlobalConst.LocalDbPath);
            loadAppSystemPropertyFile();
            InitTables();
        }

        public LocalDb(string path)
        {
            db = new SQLiteConnection(path);
            InitTables();
        }

        private static readonly Lazy<LocalDb> _instance = new Lazy<LocalDb>(() => new LocalDb());

        public static LocalDb Instance
        {
            get { return _instance.Value; }
        }

        private void InitTables()
        {
            db.CreateTable<LabHistoryModel>();
            db.CreateTable<ArtHistoryModel>();
            db.CreateTable<FamilyHistoryModel>();
            db.CreateTable<OutcomeModel>();
            db.CreateTable<PatientModel>();
            db.CreateTable<VisitModel>();
            db.CreateTable<LocationModel>();
            db.CreateTable<HepCModel>();
            db.CreateTable<UserModel>();
            db.CreateTable<ConfigurationModel>();

            DropPatientUuidColumn();
            EnsureChangeStamps();
        }

        /// <summary>
        /// Removes the Patients.Uuid column left by an earlier v5 build.
        ///
        /// The hub identifies a patient by ART number, so that column was a key
        /// with no destination. This SQLite build is 3.28 and ALTER TABLE DROP
        /// COLUMN only arrived in 3.35, so the table has to be rebuilt.
        ///
        /// Conditional on the column actually being there, so it runs once per
        /// database and is a no-op afterwards - including for databases opened
        /// later through Change database or brought in by an import.
        /// </summary>
        /// 
        public static void loadAppSystemPropertyFile()
        {
            var path = GlobalConst.GetAppSystemPropertyPath();
            if (path == null)
                return;

            XmlDocument doc = new XmlDocument();
            doc.Load(path);

            if (doc.DocumentElement.Name == "properties")
            {
                foreach (XmlNode artNode in doc.DocumentElement.ChildNodes)
                {
                    if (artNode.Name == "site-name")
                    {
                        PSiteName = artNode.InnerText;
                    }

                    if (artNode.Name == "site-code")
                    {
                        PSiteCode = artNode.InnerText;
                    }

                    if (artNode.Name == "site_state")
                    {
                        PState = artNode.InnerText;
                    }

                    if (artNode.Name == "site_township")
                    {
                        PTowhship = artNode.InnerText;
                    }
                    if (artNode.Name == "ssr_name")
                    {
                        PSSRName = artNode.InnerText;
                    }

                    


                }
            }
        }
        private void DropPatientUuidColumn()
        {
            try
            {
                var hasUuid = false;
                foreach (var c in db.GetTableInfo("Patients"))
                    if (c.Name == "Uuid") hasUuid = true;
                if (!hasUuid) return;

                db.RunInTransaction(() =>
                {
                    // In case an earlier attempt died between the rename and the drop.
                    db.Execute("DROP TABLE IF EXISTS Patients_uuid_old");
                    db.Execute("ALTER TABLE Patients RENAME TO Patients_uuid_old");

                    // The indexes followed the rename but kept their names, which
                    // would collide with the ones CreateTable is about to create.
                    db.Execute("DROP INDEX IF EXISTS IX_Patients_Uuid");
                    db.Execute("DROP INDEX IF EXISTS IX_Patients_LastUpdated");

                    db.CreateTable<PatientModel>();

                    // Copy only the columns both tables have, so this keeps working
                    // if the model gains or loses fields later.
                    var shared = new List<string>();
                    var old = new HashSet<string>();
                    foreach (var c in db.GetTableInfo("Patients_uuid_old")) old.Add(c.Name);
                    foreach (var c in db.GetTableInfo("Patients"))
                        if (old.Contains(c.Name)) shared.Add("\"" + c.Name + "\"");

                    var columnList = string.Join(", ", shared);
                    db.Execute("INSERT INTO Patients (" + columnList + ") " +
                               "SELECT " + columnList + " FROM Patients_uuid_old");

                    // Drops the renamed table along with its indexes and triggers;
                    // EnsureChangeStamps reinstates the triggers straight after.
                    db.Execute("DROP TABLE Patients_uuid_old");
                });

                LogManager.GetCurrentClassLogger().Info(
                    "Rebuilt the Patients table without the Uuid column.");
            }
            catch (Exception ex)
            {
                // The column is inert, so leaving it is far better than failing to start.
                LogManager.GetCurrentClassLogger().Error(ex,
                    "Could not drop Patients.Uuid; it remains as an unused column.");
            }
        }

        // .NET ticks for the current local time, computed in pure SQL. sqlite-net
        // stores DateTime as ticks (storeDateTimeAsTicks defaults to true), so a
        // trigger writing CURRENT_TIMESTAMP would put text in an integer column and
        // read back as garbage.
        //
        // julianday rather than strftime('%s'): '%s' is whole seconds, and an
        // import or transfer writes thousands of rows in one second. The sync reads
        // with an inclusive watermark and cannot step past a full page that shares
        // one time, so second precision wedged it on the first bulk import.
        // julianday carries SQLite's millisecond clock; 1721425.5 is the Julian
        // day of 0001-01-01, where .NET ticks begin, and there are 864000000000
        // ticks in a day.
        private const string NowTicks =
            "CAST((julianday('now','localtime') - 1721425.5) * 864000000000 AS INTEGER)";

        // Tables whose rows travel to the hub, and their primary keys.
        private static readonly string[][] StampedTables =
        {
            new[] { "Patients", "PatientId" },
            new[] { "Visits", "VisitID" },
            new[] { "Outcomes", "OutcomeId" },
            new[] { "HepCHistories", "Id" },
        };

        /// <summary>
        /// Gives every row the hub keys by Uuid one, seeds LastUpdated on rows that
        /// predate it, then installs the triggers that keep LastUpdated current.
        ///
        /// Triggers rather than stamping at each call site: these tables are
        /// written from more than thirty places across the import, transfer, Excel
        /// and rollback paths, and one missed path means an edit that never syncs.
        ///
        /// The order is the point. The triggers are dropped first and installed
        /// last, so neither the Uuid backfill nor the seed fires them - otherwise
        /// the backfill's UPDATE would stamp every pre-v5 visit with the same
        /// moment and undo the seed entirely.
        /// </summary>
        private void EnsureChangeStamps()
        {
            try
            {
                foreach (var t in StampedTables) DropStampTriggers(t[0]);

                BackfillUuids("Visits", "VisitID");
                BackfillUuids("Outcomes", "OutcomeId");

                // Seeded from each row's own clinical date, not from "now", and
                // made distinct by adding the row id in milliseconds. Many rows
                // share a date - every visit on a clinic day, every patient with no
                // visits at all - and a page of rows sharing one time is exactly
                // what an inclusive watermark cannot get past.
                var floor = new DateTime(2000, 1, 1).Ticks;
                var ms = TimeSpan.TicksPerMillisecond;

                // A patient's own latest visit. PatientModel.LastVisitDate would say
                // this, but it is [Ignore]d and so has no column to read.
                db.Execute(
                    "UPDATE Patients SET LastUpdated = COALESCE(" +
                    "(SELECT MAX(VisitDt) FROM Visits WHERE Visits.PatientId = Patients.PatientId), ?) " +
                    "+ PatientId * ? WHERE LastUpdated IS NULL", floor, ms);

                db.Execute(
                    "UPDATE Visits SET LastUpdated = " +
                    "(CASE WHEN VisitDt > 0 THEN VisitDt ELSE ? END) + VisitID * ? " +
                    "WHERE LastUpdated IS NULL", floor, ms);

                db.Execute(
                    "UPDATE Outcomes SET LastUpdated = " +
                    "(CASE WHEN OutcomeDt > 0 THEN OutcomeDt ELSE ? END) + OutcomeId * ? " +
                    "WHERE LastUpdated IS NULL", floor, ms);

                db.Execute(
                    "UPDATE HepCHistories SET LastUpdated = " +
                    "(CASE WHEN HepCVisitDate > 0 THEN HepCVisitDate ELSE ? END) + Id * ? " +
                    "WHERE LastUpdated IS NULL", floor, ms);

                foreach (var t in StampedTables) CreateStampTriggers(t[0], t[1]);
            }
            catch (Exception ex)
            {
                // Never prevent the application starting. This runs from the LocalDb
                // constructor, which the very first call to GlobalConst.loadInitData
                // materialises, so an exception here stops the app opening at all.
                // The sync dialog refuses to run while any row is unstamped.
                LogManager.GetCurrentClassLogger().Error(ex,
                    "Could not install LastUpdated change stamps; sync will be unavailable.");
            }
        }

        private void DropStampTriggers(string table)
        {
            foreach (var op in new[] { "insert", "update" })
                db.Execute("DROP TRIGGER IF EXISTS trg_" + table + "_stamp_" + op);
        }

        // Recreated on every open rather than CREATE IF NOT EXISTS, so a database
        // carrying an older definition - the second-precision one - is upgraded.
        // AFTER INSERT also covers InsertOrReplace, which SQLite runs as a delete
        // and an insert. recursive_triggers is off, so the UPDATE inside the
        // UPDATE trigger does not fire it again.
        private void CreateStampTriggers(string table, string keyColumn)
        {
            foreach (var op in new[] { "INSERT", "UPDATE" })
            {
                db.Execute(
                    "CREATE TRIGGER trg_" + table + "_stamp_" + op.ToLowerInvariant() + " " +
                    "AFTER " + op + " ON " + table + " BEGIN " +
                    "UPDATE " + table + " SET LastUpdated = " + NowTicks +
                    " WHERE " + keyColumn + " = NEW." + keyColumn + "; END");
            }
        }

        // Gives every row a UUID. Keyed on the data rather than on an "upgraded"
        // flag, so it also fixes databases opened later through Change database or
        // brought in by an import - every LocalDb, including the ones Import and
        // Export open on a file, runs this from its constructor.
        //
        // Visits and outcomes only: their UUID is what the hub stores as
        // source_ref, whereas patients are identified by ART number.
        //
        // Uuid is a non-nullable Guid, so sqlite-net maps the NULL left by
        // ALTER TABLE ADD COLUMN to Guid.Empty rather than failing. Match the
        // all-zeros form as well as NULL, or pre-v5 rows are never picked up.
        private const string BlankUuid = "00000000-0000-0000-0000-000000000000";

        // sqlite-net 1.6 has no QueryScalars, so one column is read through this.
        private class IdRow
        {
            public int Id { get; set; }
        }

        private void BackfillUuids(string table, string keyColumn)
        {
            db.RunInTransaction(() =>
            {
                var blank = db.Query<IdRow>(
                    "SELECT " + keyColumn + " AS Id FROM " + table +
                    " WHERE Uuid IS NULL OR Uuid = '' OR Uuid = ?", BlankUuid);
                foreach (var row in blank)
                    db.Execute("UPDATE " + table + " SET Uuid = ? WHERE " + keyColumn + " = ?", Guid.NewGuid(), row.Id);

                // Rows sharing a Uuid with an earlier row. guessNextVisit() clones
                // the previous visit, and a memberwise clone carried the Uuid with
                // it, so a patient's follow-ups could all end up with one. On the
                // hub that is one source_ref, so they would collapse into a single
                // row. The earliest row keeps the Uuid; the others are re-minted.
                var collisions = db.Query<IdRow>(
                    "SELECT " + keyColumn + " AS Id FROM " + table + " WHERE " + keyColumn + " NOT IN " +
                    "(SELECT MIN(" + keyColumn + ") FROM " + table + " GROUP BY Uuid)");
                foreach (var row in collisions)
                    db.Execute("UPDATE " + table + " SET Uuid = ? WHERE " + keyColumn + " = ?", Guid.NewGuid(), row.Id);
            });
        }

        public void InitData()
        {
            db.RunInTransaction(() =>
            {
                ConfigurationModel config = ConfigurationModel.getCurrentSiteGuid();
                if (config != null)
                {
                    GlobalConst.DbId = config.ConfigValue;
                }
                else
                {
                    ConfigurationModel.generateGuidForSeparatedDb();
                    ConfigurationModel.setWorkingSiteCode(PSiteCode);
                    ConfigurationModel.setWorkingSiteName(PSiteName);
                    ConfigurationModel.setMultipleSite(false);
                }
                GlobalConst.MultipleSite = ConfigurationModel.getMultipleSite();

                //var siteList = db.Table<LocationModel>().ToList();
                
                //if (siteList.Count == 0)
                //{
                //    db.Insert(new LocationModel
                //    {
                //        Name = ConfigurationModel.getCurrentSiteName(),
                //        SiteCode = ConfigurationModel.getCurrentSiteCode(),
                //        State = GlobalConst.SiteState,
                //        Township = GlobalConst.SiteTownship,
                //        date_created = DateTime.Now
                //    });
                //}
            });


            db.RunInTransaction(() =>
            {
                ConfigurationModel config = ConfigurationModel.getCurrentSiteGuid();
                if (config != null)
                {
                    GlobalConst.DbId = config.ConfigValue;
                }
                else
                {
                    ConfigurationModel.generateGuidForSeparatedDb();
                }
                GlobalConst.MultipleSite = ConfigurationModel.getMultipleSite();

               
            });


            db.RunInTransaction(() =>
            {               

                var siteList = db.Table<LocationModel>().ToList();

                if (siteList.Count == 0)
                {
                    db.Insert(new LocationModel
                    {
                        Name = ConfigurationModel.getCurrentSiteName(),
                        State = PState,
                        Township = PTowhship,
                        SSRName = PSSRName,
                        date_created = DateTime.Now
                    });
                }
            });

            if (GlobalVars.AutoLfuFlag)
            {
                db.RunInTransaction(() =>
                {
                    var allPatients = db.Table<PatientModel>().ToList();
                    var allVisits = db.Table<VisitModel>().ToList();
                    var allOutcomes = db.Table<OutcomeModel>().ToList();
                    var today = DateTime.Now.AddDays(-1);

                    foreach (var pt in allPatients)
                    {
                        var outcomes = allOutcomes.Where(x => x.PatientId == pt.PatientId.Value).OrderBy(x => x.OutcomeDt).ToList();
                        var visits = allVisits.Where(x => x.PatientId == pt.PatientId.Value).OrderBy(x => x.VisitDt).ToList();
                        if (visits.Count == 0)
                            continue;

                        var lastVisit = visits.Last();
                        var statusBefore = pt.CurrentStatus;

                        if (outcomes.Count > 0)
                        {
                            var lastOutcome = outcomes.Last();
                            /*if ((lastOutcome.OutcomeType == GlobalVars.EOF_Death) 
                            || (lastOutcome.OutcomeDt >= lastVisit.VisitDt))*/
                            if (lastOutcome.OutcomeDt.HasValue
                                && lastOutcome.OutcomeDt.Value.Date >= lastVisit.VisitDt.Date)
                            {
                                pt.CurrentStatus = lastOutcome.OutcomeType;
                            }
                            else if (lastOutcome.OutcomeDt != null && lastOutcome.OutcomeDt < lastVisit.VisitDt)
                            {
                                if (lastVisit.NextVisitDt >= today)
                                    pt.CurrentStatus = GlobalVars.STATUS_REGULAR;
                                else if (lastVisit.NextVisitDt.AddDays(GlobalVars.LFU_COUNT) > today)
                                    pt.CurrentStatus = GlobalVars.STATUS_MISSING;
                                else if (lastVisit.NextVisitDt.AddDays(GlobalVars.LFU_COUNT) <= today)
                                {
                                    pt.CurrentStatus = GlobalVars.STATUS_LFU;
                                    var lfuDt = lastVisit.NextVisitDt.AddDays(GlobalVars.LFU_COUNT);
                                    var lfu = new OutcomeModel
                                    {
                                        PatientId = pt.PatientId.Value,
                                        OutcomeType = GlobalVars.EOF_LFU,
                                        OutcomeDt = lfuDt,
                                        OutcomeReportDt = lfuDt
                                    };
                                    db.Insert(lfu);
                                }
                            }
                        }
                        else
                        {
                            if (lastVisit.NextVisitDt >= today)
                                pt.CurrentStatus = GlobalVars.STATUS_REGULAR;
                            else if (lastVisit.NextVisitDt.AddDays(GlobalVars.LFU_COUNT) > today)
                                pt.CurrentStatus = GlobalVars.STATUS_MISSING;
                            else if (lastVisit.NextVisitDt.AddDays(GlobalVars.LFU_COUNT) <= today)
                            {
                                pt.CurrentStatus = GlobalVars.STATUS_LFU;
                                var lfuDt = lastVisit.NextVisitDt.AddDays(GlobalVars.LFU_COUNT);
                                var lfu = new OutcomeModel
                                {
                                    PatientId = pt.PatientId.Value,
                                    OutcomeType = GlobalVars.EOF_LFU,
                                    OutcomeDt = lfuDt,
                                    OutcomeReportDt = lfuDt
                                };
                                db.Insert(lfu);
                            }
                        }

                        // Only when the status actually moved. The change-stamp
                        // trigger fires on every write, so rewriting every patient
                        // on every start would mark the whole cohort as changed and
                        // the next sync would resend all of it.
                        if (pt.CurrentStatus != statusBefore)
                            db.InsertOrReplace(pt);
                    }

                    #region Fix for OI
                    var OIs = allVisits.Where(x => !string.IsNullOrEmpty(x.OI) && x.OI.Contains("C") && !x.OI.Contains("OC")).ToList();
                    foreach (var v in OIs)
                    {
                        if (v.OI.Contains(","))
                        {
                            List<string> oiList = new List<string>();
                            var strArr = v.OI.Split(',');
                            foreach (var s in strArr)
                            {
                                if (s == "C")
                                {
                                    oiList.Add("OC");
                                }
                                else oiList.Add(s);
                            }
                            v.OI = string.Join(",", oiList);
                        }
                        else
                        {
                            v.OI = "OC";
                        }
                        db.InsertOrReplace(v);
                    }
                    #endregion
                });
            }
        }
    }
}
