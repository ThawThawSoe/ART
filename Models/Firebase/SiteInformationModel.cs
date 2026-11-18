using OpenMRSLite.Models.Firebase;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenMRSLite.Models
{
    public class SiteInformationModel
    {
        public string DeviceId { get; set; }
        public string AppVersion { get; set; }

        //public List<SiteDbDataModel> DbList = new List<SiteDbDataModel>();

        //public List<SiteDbDataModel> DbList = new List<SiteDbDataModel>();
        public Dictionary<string, SiteDbDataModel> DbList = new Dictionary<string, SiteDbDataModel>();
    }
}
