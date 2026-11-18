using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenMRSLite.Models.OpenMRS
{
    [Table("idgen_seq_id_gen")]
    public class IdGenSeqModel
    {
        [Key]
        public int id { get; set; }
        public int next_sequence_value { get; set; }
        public string base_character_set { get; set; }
        public string first_identifier_base { get; set; }
        public string prefix { get; set; }
        public string suffix { get; set; }
        public int? length { get; set; }
    }
}
