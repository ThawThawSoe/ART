using SQLite;
using System;


namespace OpenMRSLite.Models.V2
{
    [Table("Transactions")]
    public class TransactionModel : BaseModel
    {
        [PrimaryKey]
        public int TransactionID { get; set; }

        public string InvoiceID { get; set; }
        public string ItemID { get; set; }

        public DateTime TransactionDt { get; set; }
        public long Amount { get; set; }
        public long Used { get; set; }
        public DateTime ExpireDt { get; set; }
        public string TransactionType { get; set; }
    }
}
