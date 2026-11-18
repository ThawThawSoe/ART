using SQLite;


namespace OpenMRSLite.Models.V2
{
    [Table("ARTHistory")]
    public class ARTHistoryModel : BaseModel
    {
        [PrimaryKey]
        public int ARTHistoryID { get; set; }
        public int PatientID { get; set; }
        public int ARTType { get; set; }    //1-PMTCT, 2-Earlier ART, 3-PEP
        public int ARTPlace { get; set; }   //1 - Public, 2- Private, 3-INGO
        public string ARTDrug { get; set; }
        public string ARTStartDt { get; set; }
        public string ARTEndDt { get; set; }

    }
}
