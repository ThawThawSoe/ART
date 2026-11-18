using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenMRSLite.Models.OpenMRS
{
    [Table("global_property")]
    public class GlobalPropertyModel
    {
        [Key]
        public string property { get; set; }
        public string property_value { get; set; }
        public string description { get; set; }
        public string uuid { get; set; }
        public string datatype { get; set; }
        public string datatype_config { get; set; }
        public string preferred_handler { get; set; }
        public string handler_config { get; set; }
    }
}
