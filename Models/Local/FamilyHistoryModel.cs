using SQLite;
using System;

namespace OpenMRSLite.Models.Local
{
    [Table("FamilyHistories")]
    public class FamilyHistoryModel : ICloneable
    {
        [PrimaryKey, AutoIncrement]
        public int? FamilyId { get; set; }

       
        public int PatientId { get; set; }


        public string Name { get; set; }

   
        public int Age { get; set; }


        public int Sex { get; set; }

   
        public int Relationship { get; set; }

      
        public int HIVStatus { get; set; }

  
        public bool? ARTStatus { get; set; }

      
        public string ArtNumber { get; set; }


        #region creator and changed_by
        public int creator { get; set; }
        public DateTime date_created { get; set; }
        public int? changed_by { get; set; }
        public DateTime? date_changed { get; set; }

        #endregion

        public FamilyHistoryModel()
        {

        }

        public FamilyHistoryModel(V2.FamilyHistoriesModel old)
        {
            PatientId = old.PatientID;
            Name = old.Name;
            Age = old.Age;
            Sex = old.Sex;
            HIVStatus = old.HIVStatus;
            ARTStatus = old.ARTStatus;
        }

        public object Clone()
        {
            return this.MemberwiseClone();
        }
    }
}
