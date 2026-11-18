using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenMRSLite.Models.Firebase
{
    public class SiteDbDataModel
    {
        //public string DbId { get; set; }

        //public List<SiteDataModel> SiteList = new List<SiteDataModel>();
        public Dictionary<string, SiteDataModel> SiteList = new Dictionary<string, SiteDataModel>();
    }
}
