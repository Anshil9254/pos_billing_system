using System.ComponentModel.DataAnnotations;

namespace pos_billing_system.Models.ViewModels
{
    public class CheckoutViewModel
    {
        public CartViewModel Cart { get; set; } = new();

        [Required(ErrorMessage = "Payment method is required")]
        [Display(Name = "Payment Method")]
        public string PaymentMethod { get; set; } = PaymentMethods.Cash;

        public decimal AmountPaid { get; set; }
        public decimal Change => AmountPaid - Cart.Total;
    }

    public class CheckoutResultViewModel
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public int? BillId { get; set; }
        public string? BillNumber { get; set; }
    }
}
