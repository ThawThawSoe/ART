using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenMRSLite.Models.OpenMRS
{
    [Table("person_name")]
    public class PersonNameModel : OpenMRSBase
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int person_name_id { get; set; }

        public int person_id { get; set; }
        public PersonModel Person { get; set; }

        public bool preferred { get; set; }
        public string prefix { get; set; }
        public string given_name { get; set; }
        public string middle_name { get; set; }
        public string family_name_prefix { get; set; }
        public string family_name { get; set; }
        public string family_name2 { get; set; }
        public string family_name_suffix { get; set; }
        public string degree { get; set; }

        public PersonNameModel()
        {

        }

        public PersonNameModel(int personId, string name)
        {
            this.person_id = personId;
            this.given_name = name;
            this.family_name = "(NULL)";
        }
    }
}
