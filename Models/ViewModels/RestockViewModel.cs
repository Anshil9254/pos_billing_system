using System.ComponentModel.DataAnnotations;

namespace pos_billing_system.Models.ViewModels
{
    public class RestockViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string SKU { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public int CurrentStock { get; set; }
        public int LowStockAlert { get; set; }

        [Required(ErrorMessage = "Stock to add is required")]
        [Range(1, int.MaxValue, ErrorMessage = "Stock to add must be at least 1")]
        [Display(Name = "Stock to Add")]
        public int StockToAdd { get; set; } = 50;

        [Display(Name = "Note")]
        public string? Note { get; set; }

        // Computed
        public int NewStockLevel => CurrentStock + StockToAdd;
    }
}
