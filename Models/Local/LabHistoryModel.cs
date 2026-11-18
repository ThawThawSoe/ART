using SQLite;
using System;

namespace OpenMRSLite.Models.Local
{
    [Table("LabHistories")]
    public class LabHistoryModel : ICloneable
    {
        [PrimaryKey, AutoIncrement]
        public int? LabHistoryId { get; set; }
        public int PatientId { get; set; }
        public string TestCategory { get; set; }
        public string TestName { get; set; }
        public string Result { get; set; }
        public string Unit { get; set; }
        public DateTime ResultDt { get; set; }

        public string TestingPlace { get; set; }
        public string Remark { get; set; }

        #region creator and changed_by
        public int creator { get; set; }
        public DateTime date_created { get; set; }
        public int? changed_by { get; set; }
        public DateTime? date_changed { get; set; }

        #endregion

        public LabHistoryModel() { }

        public object Clone()
        {
            return this.MemberwiseClone();
        }
    }
}
