namespace pos_billing_system.Models.ViewModels
{
    public class SalesReportViewModel
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public decimal TotalSales { get; set; }
        public int TotalTransactions { get; set; }
        public decimal AverageOrderValue => TotalTransactions > 0 ? TotalSales / TotalTransactions : 0;
        public List<SalesReportItem> Items { get; set; } = new();
        public Dictionary<string, decimal> SalesByPaymentMethod { get; set; } = new();
        public Dictionary<string, decimal> SalesByCategory { get; set; } = new();
    }

    public class SalesReportItem
    {
        public int BillId { get; set; }
        public string BillNumber { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Tax { get; set; }
        public decimal Total { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public string Cashier { get; set; } = string.Empty;
        public int ItemCount { get; set; }
    }

    public class StockReportViewModel
    {
        public int TotalProducts { get; set; }
        public int TotalStock { get; set; }
        public decimal TotalStockValue { get; set; }
        public int LowStockCount { get; set; }
        public int OutOfStockCount { get; set; }
        public List<StockReportItem> Items { get; set; } = new();
    }

    public class StockReportItem
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string SKU { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public int LowStockThreshold { get; set; }
        public decimal Price { get; set; }
        public decimal StockValue => Quantity * Price;
        public string Status { get; set; } = string.Empty;
    }
}
