using NLog;
using OpenMRSLite.Models.Lite;
using SQLite;
using System;
using System.IO;

namespace OpenMRSLite.Helpers
{
    /// <summary>
    /// Decides which database file the application opens, moving an installation
    /// from local_v3.db3 onto local_v5.db3 on the way.
    ///
    /// The rules, in order:
    ///
    ///  1. A database the user picked by name (Change database, or the command
    ///     line) that is not called local_v3.db3 or local_v5.db3 is opened as it
    ///     is. Its schema is upgraded in place by LocalDb; it is never swapped for
    ///     some other file that happens to sit beside it.
    ///
    ///  2. Otherwise local_v5.db3 is the database. local_v3.db3 is only ever a
    ///     source to copy from, and it does not have to exist.
    ///
    ///  3. local_v5.db3 is (re)created from local_v3.db3 only when it is missing or
    ///     holds no patients while local_v3.db3 does. That second case is the one
    ///     that used to hide a clinic's data: once the app had run with no
    ///     database - a new PC, a file not yet copied in - it left an empty
    ///     local_v5.db3 behind, and every later start opened that and ignored the
    ///     real data next to it. An empty local_v5.db3 set aside that way is kept
    ///     as local_v5.empty-yyyyMMdd-HHmmss.db3, not deleted.
    ///
    /// The v3 file is copied, never renamed or deleted, so the previous database
    /// stays on disk as a fallback.
    ///
    /// Must run before GlobalConst.loadInitData(): that path reaches
    /// ConfigModel.getCurrentDB(), which materialises the LocalDb singleton and
    /// locks the SQLite connection to whichever file is current at that moment.
    /// </summary>
    public static class DbMigrator
    {
        public const string V5FileName = "artcare_v1.db3";
        public const string V3FileName = "local_v3.db3";

        private static readonly Logger logger = LogManager.GetCurrentClassLogger();

        /// <summary>This installation's own database, when none was chosen.</summary>
        private static string DefaultV5Path
        {
            get { return Path.GetFullPath("./" + V5FileName); }
        }

        /// <summary>
        /// Returns the path the application should open, migrating if needed.
        /// Falls back to the original path if anything fails - startup is never blocked.
        /// </summary>
        /// <param name="requestedPath">
        /// Database named on the command line, or null to use the stored setting.
        /// </param>
        public static string EnsureV5Database(string requestedPath)
        {
            var stored = string.IsNullOrWhiteSpace(requestedPath) ? ConfigModel.getStoredDbPath() : null;
            var source = !string.IsNullOrWhiteSpace(requestedPath) ? requestedPath
                       : !string.IsNullOrWhiteSpace(stored) ? stored
                       : "./" + V3FileName;

            try
            {
                var path = Resolve(Path.GetFullPath(source), apply: true);
                GlobalConst.LocalDbPath = path;
                Remember(path, requestedPath, stored);
                logger.Info("Opening database " + path);
                return path;
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Could not prepare " + V5FileName + "; continuing on " + source);
                return source;
            }
        }

        /// <summary>
        /// Which file a chosen path will actually open, without changing anything.
        /// For Change database, so the user is told before restarting.
        /// </summary>
        public static string Preview(string chosenPath)
        {
            try { return Resolve(Path.GetFullPath(chosenPath), apply: false); }
            catch (Exception) { return chosenPath; }
        }

        private static string Resolve(string path, bool apply)
        {
            var name = Path.GetFileName(path);
            var isV3 = string.Equals(name, V3FileName, StringComparison.OrdinalIgnoreCase);
            var isV5 = string.Equals(name, V5FileName, StringComparison.OrdinalIgnoreCase);

            // Rule 1: a database the user named is theirs to open.
            if (!isV3 && !isV5) return path;

            var directory = Path.GetDirectoryName(path);
            if (string.IsNullOrEmpty(directory)) directory = ".";
            var v5 = Path.Combine(directory, V5FileName);
            var v3 = Path.Combine(directory, V3FileName);

            var v5Patients = PatientCount(v5);
            if (v5Patients > 0) return v5;

            // Present but unreadable - locked, or damaged. Never copied over:
            // opening it lets LocalDb report the real error, whereas replacing it
            // could destroy the only copy of something.
            if (v5Patients < 0 && File.Exists(v5)) return v5;

            // Rule 3: local_v5.db3 missing or empty. Copy from local_v3.db3 only if
            // that actually has patients; otherwise local_v5.db3 as it is (or a new
            // one) is right - rule 2 - and local_v3.db3 need not exist at all.
            var v3Patients = PatientCount(v3);
            if (v3Patients <= 0)
            {
                if (apply && v5Patients < 0)
                    logger.Info("No existing database with patients in " + directory + "; starting a new " + V5FileName);
                return v5;
            }

            if (!apply) return v5;

            if (v5Patients == 0)
            {
                var aside = Path.Combine(directory,
                    "local_v5.empty-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".db3");
                MoveDatabase(v5, aside);
                logger.Warn(V5FileName + " in " + directory + " had no patients while " + V3FileName +
                            " has " + v3Patients + "; kept the empty file as " + aside + " and upgrading again.");
            }

            CopyDatabase(v3, v5);
            logger.Info("Migrated database " + v3 + " -> " + v5 + " (" + v3Patients + " patients)");
            return v5;
        }

        /// <summary>
        /// Stores the path for the next start only when the user chose it.
        ///
        /// The setting lives in %USERPROFILE%\lite.db3, which every copy of the
        /// application on the machine shares. Writing this installation's own
        /// default into it made every other copy open this one's database, so the
        /// default is never stored - and a stored value that is just this
        /// installation's default, left by an earlier build, is cleared.
        /// </summary>
        private static void Remember(string path, string requestedPath, string stored)
        {
            // A database named on the command line is a one-off.
            if (!string.IsNullOrWhiteSpace(requestedPath)) return;

            if (string.Equals(path, DefaultV5Path, StringComparison.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrWhiteSpace(stored)) ConfigModel.clearWorkingPath();
                return;
            }

            // A choice the user made, possibly updated from local_v3.db3 to the
            // local_v5.db3 beside it.
            if (!string.Equals(path, stored, StringComparison.OrdinalIgnoreCase))
                ConfigModel.setWorkingPath(path);
        }

        /// <summary>
        /// Patients in a database file: -1 if the file is missing or unreadable, 0
        /// if it has no Patients table or no rows. Read-only, so it never creates
        /// or changes the file it is asked about.
        /// </summary>
        public static int PatientCount(string path)
        {
            if (!File.Exists(path)) return -1;
            try
            {
                using (var conn = new SQLiteConnection(path, SQLiteOpenFlags.ReadOnly))
                {
                    var hasTable = conn.ExecuteScalar<int>(
                        "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'Patients'");
                    return hasTable == 0 ? 0 : conn.ExecuteScalar<int>("SELECT COUNT(*) FROM Patients");
                }
            }
            catch (Exception ex)
            {
                logger.Warn(ex, "Could not read " + path);
                return -1;
            }
        }

        private static void CopyDatabase(string source, string target)
        {
            File.Copy(source, target);

            // Carry across the write-ahead log and shared-memory files if the
            // database was left in WAL mode, so the copy does not lose the most
            // recent commits.
            foreach (var suffix in new[] { "-wal", "-shm" })
            {
                if (File.Exists(source + suffix))
                    File.Copy(source + suffix, target + suffix, true);
            }
        }

        private static void MoveDatabase(string source, string target)
        {
            File.Move(source, target);
            foreach (var suffix in new[] { "-wal", "-shm" })
            {
                if (File.Exists(source + suffix))
                    File.Move(source + suffix, target + suffix);
            }
        }
    }
}
