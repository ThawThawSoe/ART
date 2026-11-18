using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace OpenMRSLite.Models.OpenMRS
{
    [Table("person_address")]
    public class PersonAddressModel : OpenMRSBase
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int person_address_id { get; set; }

        public int person_id { get; set; }
        public PersonModel Person { get; set; }

        public bool preferred { get; set; }
        public string address1 { get; set; }
        public string address2 { get; set; }
        public string address3 { get; set; }
        public string address4 { get; set; }
        public string address5 { get; set; }
        public string address6 { get; set; }
        public string city_village { get; set; }
        public string state_province { get; set; }
        public string postal_code { get; set; }
        public string country { get; set; }
        public string latitude { get; set; }
        public string longitude { get; set; }
        public DateTime? start_date { get; set; }
        public DateTime? end_date { get; set; }
        public string county_district { get; set; }
    }
}
