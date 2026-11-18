using OpenMRSLite.Helpers;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenMRSLite.Models.OpenMRS
{
    [Table("orders")]
    public class OrderModel : OpenMRSBaseCreate
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int order_id { get; set; }

        public int patient_id { get; set; }
        // OT_xx
        public int order_type_id { get; set; } 
        public int concept_id { get; set; }
        
        public int? orderer { get; set; }
        public int? encounter_id { get; set; }
        public string instructions { get; set; }
        public DateTime? start_date { get; set; }
        public DateTime? auto_expire_date { get; set; }
        public bool discontinued { get; set; }
        public int? discontinued_by { get; set; }
        public DateTime? discontinued_date { get; set; }
        public int? discontinued_reason { get; set; }
        public string discontinued_reason_non_coded { get; set; }
        public string accession_number { get; set; }
        public string urgency { get; set; }

        public OrderModel()
        {

        }

        public OrderModel(int patientId, int orderType, int encounterId, DateTime startDt)
        {
            this.patient_id = patientId;
            this.order_type_id = orderType;
            this.encounter_id = encounterId;
            this.start_date = startDt;
            this.urgency = GlobalVars.Urgency;
        }
    }
}
