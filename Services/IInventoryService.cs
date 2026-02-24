using pos_billing_system.Models;
using pos_billing_system.Models.ViewModels;

namespace pos_billing_system.Services
{
    public interface IInventoryService
    {
        Task<List<Inventory>> GetAllInventoryAsync(int? storeId = null);
        Task<Inventory?> GetInventoryByProductIdAsync(int productId);
        Task<bool> RestockAsync(int productId, int quantity, string? note);
        Task<bool> DeductStockAsync(int productId, int quantity, string? note);
        Task<List<StockLog>> GetStockLogsAsync(int productId);
        Task<List<Inventory>> GetLowStockItemsAsync(int? storeId = null);
        Task<List<Inventory>> GetOutOfStockItemsAsync(int? storeId = null);
        Task<User?> GetCurrentUserAsync(System.Security.Claims.ClaimsPrincipal userPrincipal);
        Task<DashboardViewModel> GetDashboardDataAsync(int? storeId = null);
    }
}
