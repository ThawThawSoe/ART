using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenMRSLite.Models.OpenMRS
{
    [Table("visit_attribute")]
    public class VisitAttributeModel : OpenMRSBase
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int visit_attribute_id { get; set; }

        public int visit_id { get; set; }
        public VisitModel Visit { get; set; }

        public int attribute_type_id { get; set; }
        public string value_reference { get; set; }

        public VisitAttributeModel(int? visitId)
        {
            this.visit_id = visitId.Value;
            this.attribute_type_id = 2;     // Always NEW PATIENT - 2
            this.value_reference = "true";
        }
    }
}
