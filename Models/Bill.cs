using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pos_billing_system.Models
{
    [Table("bills")]
    public class Bill
    {
        [Key]
        [Column("bill_id")]
        public int BillId { get; set; }

        [Required]
        [Column("bill_number")]
        [StringLength(50)]
        public string BillNumber { get; set; } = string.Empty;

        [Column("user_id")]
        public int UserId { get; set; }

        [Column("customer_id")]
        public int? CustomerId { get; set; }

        [Column("subtotal")]
        public decimal Subtotal { get; set; }

        [Column("tax")]
        public decimal Tax { get; set; }

        [Column("discount")]
        public decimal Discount { get; set; }

        [Column("total")]
        public decimal Total { get; set; }

        [Column("paid_amount")]
        public decimal PaidAmount { get; set; }

        [Column("balance")]
        public decimal Balance { get; set; }

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        [ForeignKey("UserId")]
        public virtual User User { get; set; } = null!;

        [ForeignKey("CustomerId")]
        public virtual Customer? Customer { get; set; }

        public virtual ICollection<BillItem> BillItems { get; set; } = new List<BillItem>();
        public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();
    }
}
