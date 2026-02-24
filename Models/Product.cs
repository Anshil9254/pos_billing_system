using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pos_billing_system.Models
{
    [Table("products")]
    public class Product
    {
        [Key]
        [Column("product_id")]
        public int ProductId { get; set; }

        [Required]
        [Column("product_name")]
        [StringLength(200)]
        public string ProductName { get; set; } = string.Empty;

        [Required]
        [Column("sku")]
        [StringLength(50)]
        public string SKU { get; set; } = string.Empty;

        [Column("category_id")]
        public int CategoryId { get; set; }

        [Column("price")]
        public decimal Price { get; set; }

        [Column("description")]
        public string Description { get; set; } = string.Empty;

        [Column("image_url")]
        public string? ImageUrl { get; set; } = string.Empty;

        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        [Column("store_id")]
        public int? StoreId { get; set; }

        [ForeignKey("StoreId")]
        public virtual Store? Store { get; set; }

        [ForeignKey("CategoryId")]
        public virtual Category Category { get; set; } = null!;

        public virtual Inventory Inventory { get; set; } = null!;

        public virtual ICollection<StockLog> StockLogs { get; set; } = new List<StockLog>();

        public virtual ICollection<BillItem> BillItems { get; set; } = new List<BillItem>();
    }
}
