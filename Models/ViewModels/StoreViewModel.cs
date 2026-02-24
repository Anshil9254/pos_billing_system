using System.ComponentModel.DataAnnotations;

namespace pos_billing_system.Models.ViewModels
{
    public class StoreViewModel
    {
        public int StoreId { get; set; }

        [Required]
        [Display(Name = "Store Name")]
        [StringLength(100)]
        public string StoreName { get; set; } = string.Empty;

        [Display(Name = "Address")]
        public string? Address { get; set; }

        [Display(Name = "Contact Number")]
        [StringLength(20)]
        public string? ContactNumber { get; set; }

        [Display(Name = "Razorpay Key ID")]
        [StringLength(100)]
        public string? RazorpayKeyId { get; set; }

        [Display(Name = "Razorpay Key Secret")]
        [StringLength(100)]
        public string? RazorpayKeySecret { get; set; }

        [Display(Name = "GST Number")]
        [StringLength(50)]
        public string? GstNumber { get; set; }

        [Display(Name = "Is Active")]
        public bool IsActive { get; set; } = true;

        // Manager Details (for creation)
        [Required]
        [Display(Name = "Manager Name")]
        [StringLength(100)]
        public string ManagerName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [Display(Name = "Manager Email")]
        [StringLength(100)]
        public string ManagerEmail { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [Display(Name = "Manager Password")]
        [StringLength(100, MinimumLength = 6)]
        public string ManagerPassword { get; set; } = string.Empty;
    }
}
