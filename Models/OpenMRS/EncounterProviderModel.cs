using OpenMRSLite.Helpers;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Windows.Documents;

namespace OpenMRSLite.Models.OpenMRS
{
    [Table("encounter_provider")]
    public class EncounterProviderModel : OpenMRSBase
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int encounter_provider_id { get; set; }
        public int encounter_id { get; set; }
        public int provider_id { get; set; }
        public int encounter_role_id { get; set; }
        
        public EncounterProviderModel(int entId)
        {
            this.encounter_id = entId;
            this.provider_id = GlobalVars.ProvierID;
            this.encounter_role_id = 1;     // only 1
        }
    }
}
