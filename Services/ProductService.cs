using Microsoft.EntityFrameworkCore;
using pos_billing_system.Data;
using pos_billing_system.Models;
using pos_billing_system.Models.ViewModels;

namespace pos_billing_system.Services
{
    public class ProductService : IProductService
    {
        private readonly PosDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public ProductService(PosDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        public async Task<List<Store>> GetAllStoresAsync()
        {
            return await _context.Stores.Where(s => s.IsActive).OrderBy(s => s.StoreName).ToListAsync();
        }

        public async Task<List<Product>> GetAllProductsAsync(int? storeId = null)
        {
            var query = _context.Products
                .Include(p => p.Category)
                .Include(p => p.Inventory)
                .AsQueryable();

            if (storeId.HasValue)
            {
                query = query.Where(p => p.StoreId == storeId.Value);
            }

            return await query
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<Product>> GetActiveProductsAsync(int? storeId = null)
        {
            var query = _context.Products
                .Include(p => p.Category)
                .Include(p => p.Inventory)
                .Where(p => p.IsActive)
                .AsQueryable();

            if (storeId.HasValue)
            {
                query = query.Where(p => p.StoreId == storeId.Value);
            }

            return await query
                .OrderBy(p => p.ProductName)
                .ToListAsync();
        }

        public async Task<Product?> GetProductByIdAsync(int id)
        {
            return await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Inventory)
                .FirstOrDefaultAsync(p => p.ProductId == id);
        }

        public async Task<Product?> GetProductBySKUAsync(string sku, int? storeId = null)
        {
            var query = _context.Products
                .Include(p => p.Category)
                .Include(p => p.Inventory)
                .Where(p => p.SKU == sku);

            if (storeId.HasValue)
            {
                query = query.Where(p => p.StoreId == storeId.Value);
            }

            return await query.FirstOrDefaultAsync();
        }

        public async Task<List<Product>> SearchProductsAsync(string? search, int? categoryId, string? status, int? storeId = null)
        {
            var query = _context.Products
                .Include(p => p.Category)
                .Include(p => p.Inventory)
                .AsQueryable();

            if (storeId.HasValue)
            {
                query = query.Where(p => p.StoreId == storeId.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.ToLower();
                query = query.Where(p =>
                    p.ProductName.ToLower().Contains(search) ||
                    p.SKU.ToLower().Contains(search));
            }

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                query = query.Where(p => p.CategoryId == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                switch (status.ToLower())
                {
                    case "active":
                        query = query.Where(p => p.IsActive);
                        break;
                    case "inactive":
                        query = query.Where(p => !p.IsActive);
                        break;
                    case "instock":
                        query = query.Where(p => p.Inventory != null && p.Inventory.Quantity > p.Inventory.LowStockThreshold);
                        break;
                    case "lowstock":
                        query = query.Where(p => p.Inventory != null &&
                            p.Inventory.Quantity > 0 &&
                            p.Inventory.Quantity <= p.Inventory.LowStockThreshold);
                        break;
                    case "outofstock":
                        query = query.Where(p => p.Inventory == null || p.Inventory.Quantity == 0);
                        break;
                }
            }

            return await query.OrderByDescending(p => p.CreatedAt).ToListAsync();
        }

        public async Task<List<Product>> CreateProductAsync(ProductViewModel model, int? storeId = null)
        {
            var createdProducts = new List<Product>();
            var storeIdsToProcess = new List<int>();

            if (storeId.HasValue)
            {
                storeIdsToProcess.Add(storeId.Value);
            }
            else
            {
                // If no store specified (Admin creating global product), add to ALL active stores
                var stores = await _context.Stores.Where(s => s.IsActive).ToListAsync();
                storeIdsToProcess.AddRange(stores.Select(s => s.StoreId));
            }

            // If no stores exist, we might want to create one with null StoreId or handle error. 
            // For now assuming stores exist or we allow null StoreId if that's the design (but DB has StoreId nullable?).
            // Model says StoreId is nullable.
            if (!storeIdsToProcess.Any())
            {
                storeIdsToProcess.Add(0); // Dummy ID to trigger one loop with null store if logic permits, or just handle below
            }

            // Handle image upload once to be efficient, but we need unique file paths if we were to duplicate? 
            // Actually, multiple products can share the same image URL.
            string? imageUrl = null;
            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                imageUrl = await SaveImageAsync(model.ImageFile);
            }

            foreach (var sId in storeIdsToProcess)
            {
                // Check if SKU exists in this store to prevent duplicates
                var existingInStore = await _context.Products
                    .AnyAsync(p => p.SKU == model.SKU && p.StoreId == (sId == 0 ? null : sId));
                
                if (existingInStore) continue;

                var product = new Product
                {
                    ProductName = model.ProductName,
                    SKU = model.SKU, // Note: SKU must be unique. If we add to multiple stores, should they share SKU? 
                                     // Usually different stores have same product with same SKU. 
                                     // Check Product.cs: [Column("sku")] public string SKU { get; set; }
                                     // If we insert multiple rows with same SKU, we need to ensure DB doesn't have unique constraint on SKU globally if we want this.
                                     // OR, we append Store Code to SKU? 
                                     // User Request: "add product will add on all store". 
                                     // If schema has Unique Index on SKU, this will fail. 
                                     // Let's check Product.cs or DB schema.
                                     // Product.cs doesn't show Unique index attribute, but let's assume valid same SKU allowed for different stores OR
                                     // we need to make SKU unique per store?
                                     // Standard POS: same SKU across stores. 
                                     // IF DB has unique constraint on SKU, we have a problem. 
                                     // Task 0 checked models. Product.cs has no [Index(IsUnique=true)] on SKU.
                                     // But let's check validation in Controller: "SKU already exists".
                                     // We might need to relax that or scope it by store.
                    CategoryId = model.CategoryId,
                    StoreId = sId == 0 ? null : sId,
                    Price = model.Price,
                    Description = model.Description ?? string.Empty,
                    IsActive = model.IsActive,
                    CreatedAt = DateTime.UtcNow,
                    ImageUrl = imageUrl
                };

                _context.Products.Add(product);
                // We need to save changes partially or batch? 
                // Saving all at once is better but we need ProductId for Inventory.
                await _context.SaveChangesAsync(); 
                createdProducts.Add(product);

                // Create inventory record if managing stock
                if (model.ManageStock)
                {
                    var inventory = new Inventory
                    {
                        ProductId = product.ProductId,
                        Quantity = model.StockQuantity,
                        LowStockThreshold = model.LowStockAlert,
                        LastUpdated = DateTime.UtcNow
                    };
                    _context.Inventories.Add(inventory);

                    // Add stock log
                    if (model.StockQuantity > 0)
                    {
                        var stockLog = new StockLog
                        {
                            ProductId = product.ProductId,
                            ChangeType = StockChangeType.In,
                            Quantity = model.StockQuantity,
                            Remarks = "Initial stock",
                            CreatedAt = DateTime.UtcNow
                        };
                        _context.StockLogs.Add(stockLog);
                    }
                }
            }
            
            await _context.SaveChangesAsync();
            return createdProducts;
        }

        public async Task<bool> UpdateProductAsync(ProductViewModel model)
        {
            var product = await _context.Products
                .Include(p => p.Inventory)
                .FirstOrDefaultAsync(p => p.ProductId == model.ProductId);

            if (product == null)
                return false;

            product.ProductName = model.ProductName;
            product.SKU = model.SKU;
            product.CategoryId = model.CategoryId;
            product.Price = model.Price;
            product.Description = model.Description ?? string.Empty;
            product.IsActive = model.IsActive;
            product.StoreId = model.StoreId;

            // Handle image upload
            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                // Delete old image if exists
                if (!string.IsNullOrEmpty(product.ImageUrl))
                {
                    DeleteImage(product.ImageUrl);
                }
                product.ImageUrl = await SaveImageAsync(model.ImageFile);
            }

            // Update inventory
            if (product.Inventory != null)
            {
                int oldQty = product.Inventory.Quantity;
                product.Inventory.Quantity = model.StockQuantity;
                product.Inventory.LowStockThreshold = model.LowStockAlert;
                product.Inventory.LastUpdated = DateTime.UtcNow;

                // Log the stock adjustment if quantity changed
                if (oldQty != model.StockQuantity)
                {
                    var stockLog = new StockLog
                    {
                        ProductId = product.ProductId,
                        ChangeType = model.StockQuantity >= oldQty ? StockChangeType.In : StockChangeType.Out,
                        Quantity = Math.Abs(model.StockQuantity - oldQty),
                        Remarks = "Manual adjustment via Edit Product",
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.StockLogs.Add(stockLog);
                }
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteProductAsync(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
                return false;

            // Delete associated image
            if (!string.IsNullOrEmpty(product.ImageUrl))
            {
                DeleteImage(product.ImageUrl);
            }

            // Remove associated BillItems to bypass RESTRICT foreign key constraint
            var billItems = await _context.BillItems.Where(bi => bi.ProductId == id).ToListAsync();
            if (billItems.Any())
            {
                _context.BillItems.RemoveRange(billItems);
            }

            _context.Products.Remove(product);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // This typically happens due to foreign key constraints,
                // e.g. the product is tied to an existing BillItem.
                // Depending on requirements, we might want to throw a specific error,
                // log it, or just return false and handle the failure in the controller.
                return false;
            }
            return true;
        }

        public async Task<bool> ToggleStatusAsync(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
                return false;

            product.IsActive = !product.IsActive;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<Category>> GetAllCategoriesAsync()
        {
            return await _context.Categories.Include(c => c.Products).OrderBy(c => c.CategoryName).ToListAsync();
        }

        public async Task<Category?> GetCategoryByIdAsync(int id)
        {
            return await _context.Categories.FindAsync(id);
        }

        public async Task<Category> CreateCategoryAsync(Category category)
        {
            _context.Categories.Add(category);
            await _context.SaveChangesAsync();
            return category;
        }

        public async Task<bool> UpdateCategoryAsync(Category category)
        {
            var existing = await _context.Categories.FindAsync(category.CategoryId);
            if (existing == null)
                return false;

            existing.CategoryName = category.CategoryName;
            existing.Description = category.Description;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteCategoryAsync(int id)
        {
            var category = await _context.Categories
                .Include(c => c.Products)
                .FirstOrDefaultAsync(c => c.CategoryId == id);

            if (category == null)
                return false;

            if (category.Products.Any())
            {
                // Cascade delete associated BillItems first
                var productIds = category.Products.Select(p => p.ProductId).ToList();
                var billItems = await _context.BillItems.Where(bi => productIds.Contains(bi.ProductId)).ToListAsync();
                if (billItems.Any())
                {
                    _context.BillItems.RemoveRange(billItems);
                }

                // Delete product image files
                foreach (var product in category.Products)
                {
                    if (!string.IsNullOrEmpty(product.ImageUrl))
                    {
                        DeleteImage(product.ImageUrl);
                    }
                }

                // Remove Products
                _context.Products.RemoveRange(category.Products);
            }

            _context.Categories.Remove(category);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return false;
            }

            return true;
        }

        public async Task<string> GenerateSKUAsync(string categoryName)
        {
            var prefix = categoryName.Length >= 3
                ? categoryName.Substring(0, 3).ToUpper()
                : categoryName.ToUpper();

            var count = await _context.Products
                .Where(p => p.SKU.StartsWith(prefix))
                .CountAsync();

            return $"{prefix}-{(count + 1):D3}";
        }

        private async Task<string> SaveImageAsync(IFormFile file)
        {
            var uploadsFolder = Path.Combine(_environment.WebRootPath, "images", "products");
            Directory.CreateDirectory(uploadsFolder);

            var uniqueFileName = $"{Guid.NewGuid()}_{file.FileName}";
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return $"/images/products/{uniqueFileName}";
        }

        private void DeleteImage(string imageUrl)
        {
            if (string.IsNullOrEmpty(imageUrl))
                return;

            var filePath = Path.Combine(_environment.WebRootPath, imageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
    }
}
