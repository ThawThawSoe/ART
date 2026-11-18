using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SQLite;

namespace OpenMRSLite.DAL
{
    public class LocalDB2
    {
        public SQLiteConnection db;
        public LocalDB2(string fileName)
        {
            db = new SQLiteConnection(fileName);
        }
    }
}
