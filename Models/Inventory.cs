using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pos_billing_system.Models
{
    [Table("inventory")]
    public class Inventory
    {
        [Key]
        [Column("inventory_id")]
        public int InventoryId { get; set; }

        [Column("product_id")]
        public int ProductId { get; set; }

        [Column("quantity")]
        [Range(0, int.MaxValue)]
        public int Quantity { get; set; } = 0;

        [Column("low_stock_threshold")]
        public int LowStockThreshold { get; set; } = 10;

        [Column("last_updated")]
        public DateTime LastUpdated { get; set; } = DateTime.UtcNow;

        // Navigation property
        [ForeignKey("ProductId")]
        public virtual Product Product { get; set; } = null!;

        // Computed property for stock status
        [NotMapped]
        public string StockStatus
        {
            get
            {
                if (Quantity == 0) return "Out of Stock";
                if (Quantity <= LowStockThreshold) return "Low Stock";
                return "In Stock";
            }
        }

        [NotMapped]
        public bool IsLowStock => Quantity > 0 && Quantity <= LowStockThreshold;

        [NotMapped]
        public bool IsOutOfStock => Quantity == 0;
    }
}
