using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenMRSLite.Models.OpenMRS
{
    [Table("drug_order_processed")]
    public class DrugOrderProcessedModel
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int id { get; set; }
        public int? drug_order { get; set; }
        public int? patient_id { get; set; }
        public DateTime? created_date { get; set; }
        public DateTime? processed_date { get; set; }
        public bool? processed_status { get; set; }
        public string dose { get; set; }
        public string dose_regimen { get; set; }
        public Decimal? no_of_tablet { get; set; }
        public int? route_concept { get; set; }
        public int? duration_preprocess { get; set; }
        public DateTime? discontinued_date { get; set; }
        public int? discontinued_reason { get; set; }
        public string discontinued_reason_non_coded { get; set; }
        public Decimal? quantity_postprocess { get; set; }
        public string drug_regimen { get; set; }
        public string regimen_change_type { get; set; }
        public string type_of_regimen { get; set; }
        public DateTime? start_date { get; set; }
        public int? visit_id { get; set; }

        public DrugOrderProcessedModel()
        {

        }

        public DrugOrderProcessedModel(int patientId, int drugOrder, string dose, string doseRegimen, decimal numOfTablet,
            int routeConcept, int durationPreprocess, string drugRegimen, string regimenChangeType, string TypeOfRegimen,
            DateTime startDt, int visitId)
        {
            this.patient_id = patientId;
            this.drug_order = drugOrder;
            this.dose = dose;
            this.dose_regimen = doseRegimen;
            this.no_of_tablet = numOfTablet;
            this.route_concept = routeConcept;
            this.duration_preprocess = durationPreprocess;
            this.drug_regimen = drugRegimen;
            this.regimen_change_type = regimenChangeType;
            this.type_of_regimen = TypeOfRegimen;
            this.start_date = startDt;
            this.visit_id = visitId;
            this.created_date = DateTime.Now;
        }

        public DrugOrderProcessedModel(int patientId, int drugOrder, string dose, string doseRegimen, decimal numOfTablet,
            int routeConcept, int durationPreprocess, string drugRegimen, string regimenChangeType, string TypeOfRegimen,
            DateTime startDt, DateTime processed_date, bool processed_status, decimal qtyProcessed, int visitId)
            : this(patientId, drugOrder, dose, doseRegimen, numOfTablet, routeConcept, durationPreprocess, drugRegimen,
                  regimenChangeType, TypeOfRegimen, startDt, visitId)
        {
            this.processed_date = processed_date;
            this.processed_status = processed_status;
            this.quantity_postprocess = qtyProcessed;
        }
    }
}
