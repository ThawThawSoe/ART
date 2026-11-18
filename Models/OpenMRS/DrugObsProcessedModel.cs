using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenMRSLite.Models.OpenMRS
{
    [Table("drug_obs_processed")]
    public class DrugObsProcessedModel
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int id { get; set; }
        public int? obs { get; set; }
        public int? patient_id { get; set; }
        public PatientModel Patient { get; set; }

        public DateTime? created_date { get; set; }
        public DateTime? processed_date { get; set; }
        public Decimal? quantity_postprocess { get; set; }

        public DrugObsProcessedModel() { }

        public DrugObsProcessedModel(int obs_id, int patientId, DateTime obs_dt, decimal qty)
        {
            this.obs = obs_id;
            this.patient_id = patientId;
            created_date = obs_dt;
            processed_date = obs_dt;
            quantity_postprocess = qty;
        }
    }
}
