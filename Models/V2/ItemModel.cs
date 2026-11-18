using SQLite;



namespace OpenMRSLite.Models.V2
{
    [Table("Items")]
    public class ItemModel : BaseModel
    {
        [PrimaryKey]
        public string ItemID { get; set; }

        public string Name { get; set; }
        public string Description { get; set; }
        public string Unit { get; set; }
        public string Category { get; set; }
        public string Company { get; set; }
        public long CurrentBalance { get; set; }
        public long StatementBalance { get; set; }
        public long Threshold { get; set; }
        public long Price { get; set; }
        public bool IsAlert { get; set; }
        public bool IsFavourite { get; set; }

        public string Ref_1 { get; set; }
        public string Ref_2 { get; set; }
    }
}
