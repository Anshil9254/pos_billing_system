using System.ComponentModel.DataAnnotations;

namespace pos_billing_system.Models
{
    public class StorePayment
    {
        [Key]
        public int PaymentId { get; set; }

        [Required]
        public string StoreName { get; set; } = string.Empty;

        [Required]
        public string UpiId { get; set; } = string.Empty;

        public string? QrCodePath { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
