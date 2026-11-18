using System;

namespace OpenMRSLite.Models.OpenMRS
{
    public class OpenMRSBase
    {
        public int creator { get; set; }
        public DateTime date_created { get; set; }
        public int? changed_by { get; set; }
        public DateTime? date_changed { get; set; }
        public bool voided { get; set; }
        public int? voided_by { get; set; }
        public DateTime? date_voided { get; set; }
        public string void_reason { get; set; }
        public string uuid { get; set; }
    }

    public class OpenMRSBaseCreate
    {
        public int creator { get; set; }
        public DateTime date_created { get; set; }
        public bool voided { get; set; }
        public int? voided_by { get; set; }
        public DateTime? date_voided { get; set; }
        public string void_reason { get; set; }
        public string uuid { get; set; }
    }
}
