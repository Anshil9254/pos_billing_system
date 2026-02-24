using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pos_billing_system.Models
{
    [Table("stores")]
    public class Store
    {
        [Key]
        [Column("store_id")]
        public int StoreId { get; set; }

        [Required]
        [Column("store_name")]
        [StringLength(100)]
        public string StoreName { get; set; } = string.Empty;

        [Column("address")]
        public string? Address { get; set; }

        [Column("contact_number")]
        [StringLength(20)]
        public string? ContactNumber { get; set; }

        [Column("upi_id")]
        [StringLength(50)]
        public string? UpiId { get; set; }

        [Column("razorpay_key_id")]
        [StringLength(100)]
        public string? RazorpayKeyId { get; set; }

        [Column("razorpay_key_secret")]
        [StringLength(100)]
        public string? RazorpayKeySecret { get; set; }

        [Column("gst_number")]
        [StringLength(50)]
        public string? GstNumber { get; set; }

        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public virtual ICollection<User> Users { get; set; } = new List<User>();
    }
}
