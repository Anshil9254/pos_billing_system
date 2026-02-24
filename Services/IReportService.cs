using pos_billing_system.Models.ViewModels;

namespace pos_billing_system.Services
{
    public interface IReportService
    {
        Task<SalesReportViewModel> GetSalesReportAsync(DateTime startDate, DateTime endDate, int? storeId = null);
        Task<SalesReportViewModel> GetDailySalesReportAsync(DateTime date, int? storeId = null);
        Task<SalesReportViewModel> GetMonthlySalesReportAsync(int year, int month, int? storeId = null);
        Task<StockReportViewModel> GetStockReportAsync(int? storeId = null);
        Task<StockReportViewModel> GetLowStockReportAsync(int? storeId = null);
    }
}
