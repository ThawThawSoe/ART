using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenMRSLite.Models.OpenMRS
{
    [Table("drug_order")]
    public class DrugOrderModel
    {
        [Key]
        public int order_id { get; set; }
        [ForeignKey("order_id")]
        public OrderModel Order { get; set; }
        public int? drug_inventory_id { get; set; }
        public Decimal? dose { get; set; }
        public Decimal? equivalent_daily_dose { get; set; }
        public string units { get; set; }
        public string frequency { get; set; }
        public bool prn { get; set; }
        public bool complex { get; set; }
        public int? quantity { get; set; }

        public DrugOrderModel()
        {

        }

        public DrugOrderModel(int orderID, string units, string freq)
        {
            this.order_id = orderID;
            this.units = units;
            this.frequency = freq;
        }
    }
}
