using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pos_billing_system.Models
{
    [Table("promo_codes")]
    public class PromoCode
    {
        [Key]
        [Column("promo_id")]
        public int PromoId { get; set; }

        [Required]
        [Column("code")]
        [StringLength(50)]
        public string Code { get; set; } = string.Empty;

        [Required]
        [Column("discount_type")] // "Percentage" or "Fixed"
        [StringLength(20)]
        public string DiscountType { get; set; } = "Percentage";

        [Column("value")]
        public decimal Value { get; set; }

        [Required]
        [Column("scope")] // "Global", "Category", "Product"
        [StringLength(20)]
        public string Scope { get; set; } = "Global";

        [Column("target_id")] // CategoryId or ProductId (nullable)
        public int? TargetId { get; set; }

        [Column("min_order_amount")]
        public decimal? MinOrderAmount { get; set; }

        [Column("max_discount_amount")]
        public decimal? MaxDiscountAmount { get; set; } // Cap for percentage discounts

        [Column("start_date")]
        public DateTime StartDate { get; set; }

        [Column("end_date")]
        public DateTime EndDate { get; set; }

        [Column("usage_limit")]
        public int? UsageLimit { get; set; }

        [Column("usage_count")]
        public int UsageCount { get; set; } = 0;

        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Store Scoping
        [Column("store_id")]
        public int? StoreId { get; set; } // Null = Global (Admin), Value = Store Specific (Manager)

        [ForeignKey("StoreId")]
        public Store? Store { get; set; }
    }
}
