using OpenMRSLite.DAL;
using OpenMRSLite.Helpers;
using OpenMRSLite.Models.Local;
using SQLite;

namespace OpenMRSLite.Models.Lite
{
    [Table("Configurations")]
    public class ConfigModel
    {
        [PrimaryKey]
        public string ConfigName { get; set; }
        public string ConfigValue { get; set; }

        #region Config Values
        static string DB_PATH = "CONFIG_DB_PATH";
        #endregion

        public ConfigModel()
        {

        }

        // Reads the stored database path without touching LocalDb. getCurrentDB()
        // below materialises the LocalDb singleton as a side effect, which locks
        // the connection to whatever path is current - too early for the migrator.
        public static string getStoredDbPath()
        {
            var dbPath = LiteDb.Instance.db.Table<ConfigModel>().FirstOrDefault(x => x.ConfigName == DB_PATH);
            return dbPath == null ? null : dbPath.ConfigValue;
        }

        public static string getCurrentDB()
        {
            var dbPath = LiteDb.Instance.db.Table<ConfigModel>().FirstOrDefault(x => x.ConfigName == DB_PATH);
            if (dbPath != null)
            {
                GlobalConst.LocalDbPath = dbPath.ConfigValue;                
            }

            GlobalConst.SiteName = ConfigurationModel.getCurrentSiteName();
            GlobalConst.SiteCode = ConfigurationModel.getCurrentSiteCode();
            GlobalConst.MultipleSite = ConfigurationModel.getMultipleSite();

            return GlobalConst.LocalDbPath;
        }

        // Back to "this installation's own database". Used by DbMigrator, because
        // the setting is shared by every copy of the application on the machine.
        public static void clearWorkingPath()
        {
            LiteDb.Instance.db.Execute("DELETE FROM Configurations WHERE ConfigName = ?", DB_PATH);
        }

        public static void setWorkingPath(string currentDB)
        {
            var config = new ConfigModel()
            {
                ConfigName = DB_PATH,
                ConfigValue = currentDB
            };
            LiteDb.Instance.db.InsertOrReplace(config);
        }
    }
}
