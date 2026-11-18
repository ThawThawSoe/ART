using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenMRSLite.Models.OpenMRS
{
    [Table("person")]
    public class PersonModel : OpenMRSBase
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int person_id { get; set; }

        public string gender { get; set; }
        public DateTime? birthdate { get; set; }
        public bool birthdate_estimated { get; set; }
        public bool dead { get; set; }
        public DateTime? death_date { get; set; }
        public int? cause_of_death { get; set; }
    }
}
