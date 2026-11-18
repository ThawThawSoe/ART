using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenMRSLite.Models.OpenMRS
{
    [Table("person_attribute")]
    public class PersonAttributeModel : OpenMRSBase
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int person_attribute_id { get; set; }

        public int person_id { get; set; }
        public PersonModel Person { get; set; }

        public string value { get; set; }
        public int person_attribute_type_id { get; set; }
    }
}
