using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenMRSLite.Models.OpenMRS
{
    [Table("patient_identifier")]
    public class PatientIdentifierModel : OpenMRSBase
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int patient_identifier_id { get; set; }

        public int patient_id { get; set; }
        public PatientModel Patient { get; set; }
        public string identifier { get; set; }
        public int identifier_type { get; set; }
        public bool preferred { get; set; }
        public int? location_id { get; set; }
    }
}
