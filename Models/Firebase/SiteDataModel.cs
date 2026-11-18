using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenMRSLite.Models.Firebase
{
    public class SiteDataModel
    {
        //public string SiteName { get; set; }
        public DateTime ProcessedDatetime { get; set; }
        public int MaleTotal { get; set; }
        public int FemaleTotal { get; set; }
    }
}
