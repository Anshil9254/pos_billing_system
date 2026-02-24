using pos_billing_system.Models;
using pos_billing_system.Models.ViewModels;

namespace pos_billing_system.Services
{
    public interface IProductService
    {
        Task<List<Product>> GetAllProductsAsync(int? storeId = null);
        Task<List<Product>> GetActiveProductsAsync(int? storeId = null);
        Task<Product?> GetProductByIdAsync(int id);
        Task<Product?> GetProductBySKUAsync(string sku, int? storeId = null);
        Task<List<Product>> SearchProductsAsync(string? search, int? categoryId, string? status, int? storeId = null);
        Task<List<Product>> CreateProductAsync(ProductViewModel model, int? storeId = null);
        Task<List<Store>> GetAllStoresAsync();
        Task<bool> UpdateProductAsync(ProductViewModel model);
        Task<bool> DeleteProductAsync(int id);
        Task<bool> ToggleStatusAsync(int id);
        Task<List<Category>> GetAllCategoriesAsync();
        Task<Category?> GetCategoryByIdAsync(int id);
        Task<Category> CreateCategoryAsync(Category category);
        Task<bool> UpdateCategoryAsync(Category category);
        Task<bool> DeleteCategoryAsync(int id);
        Task<string> GenerateSKUAsync(string categoryName);
    }
}
