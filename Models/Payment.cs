using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pos_billing_system.Models
{
    [Table("payments")]
    public class Payment
    {
        [Key]
        [Column("payment_id")]
        public int PaymentId { get; set; }

        [Column("bill_id")]
        public int BillId { get; set; }

        [Required]
        [Column("payment_method")]
        [StringLength(20)]
        public string PaymentMethod { get; set; } = string.Empty; // Cash, UPI, Card, BNPL

        [Column("amount")]
        public decimal Amount { get; set; }

        [Column("transaction_id")]
        [StringLength(100)]
        public string? TransactionId { get; set; }

        [Column("payment_status")]
        [StringLength(20)]
        public string PaymentStatus { get; set; } = "Completed";

        [Column("payment_date")]
        public DateTime PaymentDate { get; set; } = DateTime.UtcNow;

        // Navigation property
        [ForeignKey("BillId")]
        public virtual Bill Bill { get; set; } = null!;
    }

    public static class PaymentMethods
    {
        public const string Cash = "Cash";
        public const string UPI = "UPI";
        public const string Card = "Card";
        public const string BNPL = "BNPL";
    }

    public static class PaymentStatuses
    {
        public const string Pending = "Pending";
        public const string Completed = "Completed";
        public const string Failed = "Failed";
        public const string Refunded = "Refunded";
    }
}
