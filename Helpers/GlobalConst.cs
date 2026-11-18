using OpenMRSLite.Models.Lite;
using OpenMRSLite.Models.Local;
using System;
using System.Diagnostics;
using System.Reflection;
using System.Xml;

namespace OpenMRSLite.Helpers
{
    public static class GlobalConst
    {
        public static string LocalDbPath = "./artcare_v1.db3";
        public static string LiteDbPath = string.Format("{0}/{1}",Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "lite.db3");
        public static string SiteName = "STD Team";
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

            //loadAppSystemPropertyFile();
        }

        

        public static void loadAppSystemPropertyFile()
        {
            XmlDocument doc = new XmlDocument();
            doc.Load("AppSystem_Properties.xml");

            if (doc.DocumentElement.Name == "properties")
            {
                foreach (XmlNode artNode in doc.DocumentElement.ChildNodes)
                {
                    if (artNode.Name == "site-name")
                    {
                        SiteName = artNode.InnerText;
                    }
                    
                }
            }
        }
    }
}
