using OpenMRSLite.Helpers;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenMRSLite.Models.OpenMRS
{
    [Table("patient")]
    public class PatientModel
    {
        [Key]
        public int patient_id { get; set; }
        [ForeignKey("patient_id")]
        public PersonModel Person { get; set; }
        public int? tribe { get; set; }
        public int creator { get; set; }
        public DateTime date_created { get; set; }
        public int? changed_by { get; set; }
        public DateTime? date_changed { get; set; }
        public bool voided { get; set; }
        public int? voided_by { get; set; }
        public DateTime? date_voided { get; set; }

        public PatientModel()
        {

        }

        public PatientModel(int patientId)
        {
            this.patient_id = patientId;
            this.creator = GlobalVars.UserID;
            this.date_created = DateTime.Now;
            this.changed_by = GlobalVars.UserID;
            this.date_changed = DateTime.Now;
            this.voided = false;
        }
    }
}
