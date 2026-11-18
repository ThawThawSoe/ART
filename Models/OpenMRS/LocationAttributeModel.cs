using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenMRSLite.Models.OpenMRS
{
    [Table("location_attribute")]
    public class LocationAttributeModel : OpenMRSBase
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int location_attribute_id { get; set; }
        public int location_id { get; set; }

        public int attribute_type_id { get; set; }
        public string value_reference { get; set; }
    }
}
