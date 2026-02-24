namespace pos_billing_system.Models.ViewModels
{
    public class DashboardViewModel
    {
        public int TotalProducts { get; set; }
        public int InStockProducts { get; set; }
        public int LowStockProducts { get; set; }
        public int OutOfStockProducts { get; set; }
        public decimal TodaySales { get; set; }
        public int TodayTransactions { get; set; }
        public decimal MonthlySales { get; set; }
        public int MonthlyTransactions { get; set; }
        public List<LowStockAlert> LowStockAlerts { get; set; } = new();
        public List<RecentSale> RecentSales { get; set; } = new();
    }

    public class LowStockAlert
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string SKU { get; set; } = string.Empty;
        public int CurrentStock { get; set; }
        public int LowStockThreshold { get; set; }
    }

    public class RecentSale
    {
        public int BillId { get; set; }
        public string BillNumber { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public DateTime CreatedAt { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
    }
}
