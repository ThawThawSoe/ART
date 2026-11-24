using OpenMRSLite.Models.Lite;
using OpenMRSLite.Models.Local;
using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Xml;

namespace OpenMRSLite.Helpers
{
    public static class GlobalConst
    {
        public static string LocalDbPath = "./artcare_v1.db3";
        public static string LiteDbPath = string.Format("{0}/{1}",Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "lite.db3");
        public static string SiteName = "STD Team";
        public static string SiteState = "Site State";
        public static string SiteTownship = "Site Township";
        public static string SiteCode = "000";
        public static string DbId = "12345";
        public static string AppVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
        public static bool MultipleSite = false;

        public static UserModel currentUser = new UserModel();

        public static void loadInitData(string path)
        {
            Debug.WriteLine(path);
            if (string.IsNullOrEmpty(path))
                LocalDbPath = ConfigModel.getCurrentDB();
            else
                LocalDbPath = path;

            loadAppSystemPropertyFile();
        }

        

        public static void loadAppSystemPropertyFile()
        {
            var path = GetAppSystemPropertyPath();
            if (path == null)
                return;

            XmlDocument doc = new XmlDocument();
            doc.Load(path);

            if (doc.DocumentElement.Name == "properties")
            {
                foreach (XmlNode artNode in doc.DocumentElement.ChildNodes)
                {
                    if (artNode.Name == "site_state")
                    {
                        SiteState = artNode.InnerText;
                    }

                    if (artNode.Name == "site_township")
                    {
                        SiteTownship = artNode.InnerText;
                    }

                }
            }
        }

        internal static string GetAppSystemPropertyPath()
        {
            const string fileName = "AppSystem_Properties.xml";
            var path = Path.GetFullPath(fileName);
            if (File.Exists(path))
                return path;

            path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName);
            return File.Exists(path) ? path : null;
        }
    }
}
