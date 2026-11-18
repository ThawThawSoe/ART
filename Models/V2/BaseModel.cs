using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenMRSLite.Models.V2
{
    public class BaseModel
    {
        public bool IsComplete { get; set; }
        public int creator { get; set; }
        public DateTime createdDt { get; set; }

        public int updater { get; set; }
        public DateTime updatedDt { get; set; }
    }
}
