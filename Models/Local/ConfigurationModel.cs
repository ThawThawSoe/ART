using SQLite;
using OpenMRSLite.DAL;
using OpenMRSLite.Helpers;
using System;
using System.Xml;

namespace OpenMRSLite.Models.Local
{
    [Table("Configurations")]
    public class ConfigurationModel
    {
        [PrimaryKey]
        public string ConfigName { get; set; }
        public string ConfigValue { get; set; }
        //public string ConfigSiteName { get; set; }

        #region Config Values
        static string SiteName = "SITE_NAME";
        static string SiteCode = "SITE_CODE";
        static string MultipleSite = "MULTI_SITE";
        public static string DbId = "DB_ID";




        public static string PropertySiteName = "SITE_NAME";
        #endregion

        public ConfigurationModel()
        {
           //loadAppSystemPropertyFile();
        }

        #region Site Name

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
                        PropertySiteName = artNode.InnerText;
                    }
                    

                }
            }
        }
        public static string getCurrentSiteName()
        {

            //var dbPath = LocalDb.Instance.db.Table<ConfigurationModel>().FirstOrDefault(x => x.ConfigSiteName == PropertySiteName);
            //if (dbPath != null)
            //{               
            //    GlobalConst.SiteName = dbPath.ConfigSiteName;
            //}          


            //return GlobalConst.SiteName;

            var dbPath = LocalDb.Instance.db.Table<ConfigurationModel>().FirstOrDefault(x => x.ConfigName == SiteName);
            if (dbPath != null)
                GlobalConst.SiteName = dbPath.ConfigValue;

            return GlobalConst.SiteName;
        }

        public static void setWorkingSiteName(string currentSite)
        {
            var config = new ConfigurationModel()
            {
                ConfigName = SiteName,
                ConfigValue = currentSite
            };
            LocalDb.Instance.db.InsertOrReplace(config);
        }
        #endregion

        #region Site Code
        public static string getCurrentSiteCode()
        {
            var dbPath = LocalDb.Instance.db.Table<ConfigurationModel>().FirstOrDefault(x => x.ConfigName == SiteCode);
            if (dbPath != null)
                GlobalConst.SiteCode = dbPath.ConfigValue;

            return GlobalConst.SiteCode;
        }

        public static void setWorkingSiteCode(string currentSiteCode)
        {
            var config = new ConfigurationModel()
            {
                ConfigName = SiteCode,
                ConfigValue = currentSiteCode
            };
            LocalDb.Instance.db.InsertOrReplace(config);
        }
        #endregion

        #region Multiple Site
        public static bool getMultipleSite()
        {
            var dbPath = LocalDb.Instance.db.Table<ConfigurationModel>().FirstOrDefault(x => x.ConfigName == MultipleSite);
            if (dbPath != null)
                GlobalConst.MultipleSite = bool.Parse(dbPath.ConfigValue);

            return GlobalConst.MultipleSite;
        }

        public static void setMultipleSite(bool Xple)
        {
            var config = new ConfigurationModel()
            {
                ConfigName = MultipleSite,
                ConfigValue = Xple.ToString()
            };
            LocalDb.Instance.db.InsertOrReplace(config);
        }
        #endregion

        #region SiteGuid
        public static ConfigurationModel getCurrentSiteGuid()
        {
            var dbPath = LocalDb.Instance.db.Table<ConfigurationModel>().FirstOrDefault(x => x.ConfigName == DbId);
            return dbPath;
        }

        public static void generateGuidForSeparatedDb()
        {
            var config = new ConfigurationModel()
            {
                ConfigName = DbId,
                ConfigValue = Guid.NewGuid().ToString(),
                //ConfigSiteName = PropertySiteName
            };
            LocalDb.Instance.db.InsertOrReplace(config);
            GlobalConst.DbId = config.ConfigValue;
        }
        #endregion
    }
}
