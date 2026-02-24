using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pos_billing_system.Models
{
    [Table("stock_logs")]
    public class StockLog
    {
        [Key]
        [Column("log_id")]
        public int LogId { get; set; }

        [Column("product_id")]
        public int ProductId { get; set; }

        [Required]
        [Column("change_type")]
        public int ChangeType { get; set; } // 1 = IN, 2 = OUT

        [Column("quantity")]
        public int Quantity { get; set; }
        
        // ... (rest of class)

        [Column("remarks")]
        public string? Remarks { get; set; }

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation property
        [ForeignKey("ProductId")]
        public virtual Product Product { get; set; } = null!;
    }

    public static class StockChangeType
    {
        public const int In = 1;
        public const int Out = 2;
    }
}
