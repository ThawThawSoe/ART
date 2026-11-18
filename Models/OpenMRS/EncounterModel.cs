using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenMRSLite.Models.OpenMRS
{
    [Table("encounter")]
    public class EncounterModel : OpenMRSBase
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int encounter_id { get; set; }

        // ET_XX
        public int encounter_type { get; set; }

        public int patient_id { get; set; }
        public PatientModel Patient { get; set; }
        public int? location_id { get; set; }
        public int? form_id { get; set; }
        public DateTime encounter_datetime { get; set; }

        public int? visit_id { get; set; }
        [ForeignKey("visit_id")]
        public VisitModel Visit { get; set; }

        public EncounterModel()
        {

        }

        public EncounterModel(int patientId, int encounterType, DateTime entryDt, int locationId, int? visitId)
        {
            this.patient_id = patientId;
            this.encounter_type = encounterType;
            this.encounter_datetime = entryDt;
            this.location_id = locationId;
            this.visit_id = visitId;
        }

        public EncounterModel(int patientId, int encounterType, DateTime entryDt, int locationId, int? visitId, int formId)
            : this(patientId, encounterType, entryDt, locationId, visitId)
        {
            this.form_id = formId;
        }

    }
}
