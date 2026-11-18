using SQLite;


namespace OpenMRSLite.Models.V2
{
    [Table("FamilyHistories")]
    public class FamilyHistoriesModel : BaseModel
    {
        [PrimaryKey]
        public int FamilyID { get; set; }

        public int PatientID { get; set; }
        public string Name { get; set; }
        public int Age { get; set; }
        public int Sex { get; set; }
        public int HIVStatus { get; set; }
        public bool? ARTStatus { get; set; }
        
        public FamilyHistoriesModel()
        {

        }
    }
}
