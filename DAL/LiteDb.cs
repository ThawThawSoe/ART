using OpenMRSLite.Helpers;
using OpenMRSLite.Models.Lite;
using SQLite;
using System;
using System.Linq;

namespace OpenMRSLite.DAL
{
    public class LiteDb
    {
        public SQLiteConnection db;
        private LiteDb()
        {
            db = new SQLiteConnection(GlobalConst.LiteDbPath);
            InitTables();
        }

        private static readonly Lazy<LiteDb> _instance = new Lazy<LiteDb>(() => new LiteDb());

        public static LiteDb Instance
        {
            get { return _instance.Value; }
        }

        private void InitTables()
        {
            db.CreateTable<ConfigModel>();
        }
    }
}
