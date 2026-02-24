using pos_billing_system.Models;
using pos_billing_system.Models.ViewModels;

namespace pos_billing_system.Services
{
    public interface IBillingService
    {
        Task<Bill> CreateBillAsync(CartViewModel cart, int userId, string paymentMethod, decimal paidAmount, int? customerId = null, string? transactionId = null);
        Task<Bill?> GetBillByIdAsync(int billId);
        Task<Bill?> GetBillByNumberAsync(string billNumber);
        Task<List<Bill>> GetBillsByDateRangeAsync(DateTime startDate, DateTime endDate);
        Task<List<Bill>> GetBillsByUserAsync(int userId);
        Task<string> GenerateBillNumberAsync();
        
        // UPI & Payment
        Task<Store?> GetStoreByUserIdAsync(int userId);
        
        // Settlement
        Task<Bill> SettleBillAsync(int billId, decimal amount, string paymentMethod, string? transactionId = null);
    }
}
