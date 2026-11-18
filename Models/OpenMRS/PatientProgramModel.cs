using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenMRSLite.Models.OpenMRS
{
    [Table("patient_program")]
    public class PatientProgramModel : OpenMRSBase
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int patient_program_id { get; set; }

        public int patient_id { get; set; }
        public PatientModel Patient { get; set; }

        public int program_id { get; set; }
        public DateTime? date_enrolled { get; set; }
        public DateTime? date_completed { get; set; }
        public int? location_id { get; set; }
        public int? outcome_concept_id { get; set; }
        public int? visit_id { get; set; }

        public PatientProgramModel()
        {

        }

        public PatientProgramModel(int patientId, int programId, DateTime enrollDt, int locationId, int? visitId)
        {
            this.patient_id = patientId;
            this.program_id = programId;
            this.date_enrolled = enrollDt;
            this.location_id = locationId;
            this.visit_id = visitId;
        }
    }
}
