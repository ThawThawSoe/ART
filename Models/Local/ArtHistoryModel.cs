using SQLite;
using System;

namespace OpenMRSLite.Models.Local
{
    [Table("ARTHistories")]
    public class ArtHistoryModel : ICloneable
    {
        [PrimaryKey, AutoIncrement]
        public int? ArtHistoryId { get; set; }
       
        public int PatientId { get; set; }
        public int ArtPlace { get; set; }   //1 - Public, 2- Private, 3-INGO
        
        
        public int ArtLine { get; set; }

       
        public string ArtDrug { get; set; }

      
        public string ArtDosage { get; set; } = "";

       
        public DateTime? ArtStartDt { get; set; }

    
        public DateTime? ArtEndDt { get; set; }

        #region creator and changedby
        public int creator { get; set; }
        public DateTime date_created { get; set; }
        public int? changed_by { get; set; }
        public DateTime? date_changed { get; set; }
        #endregion

        public ArtHistoryModel()
        {

        }

        public ArtHistoryModel(V2.ARTHistoryModel old)
        {
            PatientId = old.PatientID;
            ArtPlace = old.ARTPlace;
            ArtLine = 1;
            ArtDrug = old.ARTDrug;
            
            ArtStartDt = null;
            if (old.ARTStartDt != null)
                ArtStartDt = DateTime.Parse(old.ARTStartDt);

            ArtEndDt = null;
            if (old.ARTEndDt != null)
                ArtEndDt = DateTime.Parse(old.ARTEndDt);
        }

        public object Clone()
        {
            return this.MemberwiseClone();
        }
    }
}
