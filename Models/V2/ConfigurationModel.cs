using SQLite;

namespace OpenMRSLite.Models.V2
{
    [Table("Configurations")]
    public class ConfigurationModel : BaseModel
    {
        [PrimaryKey]
        public string ConfigName { get; set; }
        public string ConfigValue { get; set; }
    }
}
