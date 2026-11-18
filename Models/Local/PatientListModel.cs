using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenMRSLite.Models.Local
{
    public class PatientListModel : PatientModel
    {
        public bool isSelected { get; set; } = false;
    }
}
