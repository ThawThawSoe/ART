using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenMRSLite.Models.OpenMRS
{
    [Table("visit")]
    public class VisitModel : OpenMRSBase
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int visit_id { get; set; }

        public int patient_id { get; set; }
        public PatientModel Patient { get; set; }
        public int visit_type_id { get; set; }

        public DateTime date_started { get; set; }
        public DateTime? date_stopped { get; set; }
        public int? indication_concept_id { get; set; }
        public int? location_id { get; set; }

        public VisitModel()
        {
            this.visit_type_id = OpenMRSCodes.VISIT_FU;
        }

        public VisitModel(int ptId , DateTime startDt, DateTime endDt, int locationId) : this()
        {
            this.patient_id = ptId;
            this.date_started = startDt;
            this.date_stopped = endDt;
            this.location_id = locationId;
        }
    }
}
