namespace pos_billing_system.Models.ViewModels
{
    public class CartViewModel
    {
        public List<CartItem> Items { get; set; } = new();
        public decimal Subtotal => Items.Sum(i => i.Total);
        public decimal TaxRate { get; set; } = 0.18m; // 10% GST
        
        public string? DiscountCode { get; set; }
        public decimal DiscountAmount { get; set; }
        public string? DiscountType { get; set; } // "Percentage" or "Fixed"
        public decimal DiscountValue { get; set; } // The raw value (e.g. 10 for 10%)

        public decimal Tax => (Subtotal - DiscountAmount) * TaxRate;
        public decimal Total => (Subtotal - DiscountAmount) + Tax;
        public int TotalItems => Items.Sum(i => i.Quantity);
    }

    public class CartItem
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public int StockQuantity { get; set; } = int.MaxValue; // Available stock; MaxValue = unlimited
        public decimal Total => Price * Quantity;
    }

    public class AddToCartRequest
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; } = 1;
    }

    public class UpdateCartRequest
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }
}
