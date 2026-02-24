using Microsoft.EntityFrameworkCore;
using pos_billing_system.Data;
using pos_billing_system.Models;
using pos_billing_system.Models.ViewModels;

namespace pos_billing_system.Services
{
    public class InventoryService : IInventoryService
    {
        private readonly PosDbContext _context;

        public InventoryService(PosDbContext context)
        {
            _context = context;
        }

        public async Task<List<Inventory>> GetAllInventoryAsync(int? storeId = null)
        {
            var query = _context.Inventories
                .Include(i => i.Product)
                .ThenInclude(p => p.Category)
                .AsQueryable();

            if (storeId.HasValue)
            {
                query = query.Where(i => i.Product.StoreId == storeId.Value);
            }

            return await query
                .OrderBy(i => i.Product.ProductName)
                .ToListAsync();
        }

        public async Task<Inventory?> GetInventoryByProductIdAsync(int productId)
        {
            return await _context.Inventories
                .Include(i => i.Product)
                .ThenInclude(p => p.Category)
                .FirstOrDefaultAsync(i => i.ProductId == productId);
        }

        public async Task<bool> RestockAsync(int productId, int quantity, string? note)
        {
            var inventory = await _context.Inventories.FindAsync(productId);
            if (inventory == null)
            {
                // Check if product exists
                var product = await _context.Products.FindAsync(productId);
                if (product == null)
                    return false;

                // Create inventory record
                inventory = new Inventory
                {
                    ProductId = productId,
                    Quantity = 0,
                    LowStockThreshold = 10
                };
                _context.Inventories.Add(inventory);
            }

            inventory.Quantity += quantity;
            inventory.LastUpdated = DateTime.UtcNow;

            // Add stock log
            var stockLog = new StockLog
            {
                ProductId = productId,
                ChangeType = StockChangeType.In,
                Quantity = quantity,
                Remarks = note ?? "Restocked",
                CreatedAt = DateTime.UtcNow
            };
            _context.StockLogs.Add(stockLog);

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeductStockAsync(int productId, int quantity, string? note)
        {
            var inventory = await _context.Inventories.FirstOrDefaultAsync(i => i.ProductId == productId);
            if (inventory == null || inventory.Quantity < quantity)
                return false;

            inventory.Quantity -= quantity;
            inventory.LastUpdated = DateTime.UtcNow;

            // Add stock log
            var stockLog = new StockLog
            {
                ProductId = productId,
                ChangeType = StockChangeType.Out,
                Quantity = quantity,
                Remarks = note ?? "Sold",
                CreatedAt = DateTime.UtcNow
            };
            _context.StockLogs.Add(stockLog);

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<StockLog>> GetStockLogsAsync(int productId)
        {
            return await _context.StockLogs
                .Include(s => s.Product)
                .Where(s => s.ProductId == productId)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<Inventory>> GetLowStockItemsAsync(int? storeId = null)
        {
            var query = _context.Inventories
                .Include(i => i.Product)
                .ThenInclude(p => p.Category)
                .Where(i => i.Quantity > 0 && i.Quantity <= i.LowStockThreshold)
                .AsQueryable();

            if (storeId.HasValue)
            {
                query = query.Where(i => i.Product.StoreId == storeId.Value);
            }

            return await query
                .OrderBy(i => i.Quantity)
                .ToListAsync();
        }

        public async Task<List<Inventory>> GetOutOfStockItemsAsync(int? storeId = null)
        {
            var query = _context.Inventories
                .Include(i => i.Product)
                .ThenInclude(p => p.Category)
                .Where(i => i.Quantity == 0)
                .AsQueryable();

            if (storeId.HasValue)
            {
                query = query.Where(i => i.Product.StoreId == storeId.Value);
            }

            return await query.ToListAsync();
        }

        public async Task<DashboardViewModel> GetDashboardDataAsync(int? storeId = null)
        {
            var today = DateTime.UtcNow.Date;
            today = DateTime.SpecifyKind(today, DateTimeKind.Utc);
            var startOfMonth = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            // Base Queries
            var productsQuery = _context.Products.AsQueryable();
            var inventoryQuery = _context.Inventories.Include(i => i.Product).AsQueryable();
            var billsQuery = _context.Bills
                .Include(b => b.User)
                .AsQueryable();

            if (storeId.HasValue)
            {
                productsQuery = productsQuery.Where(p => p.StoreId == storeId.Value);
                inventoryQuery = inventoryQuery.Where(i => i.Product.StoreId == storeId.Value);
                billsQuery = billsQuery.Where(b => b.User.StoreId == storeId.Value);
            }

            var dashboard = new DashboardViewModel
            {
                TotalProducts = await productsQuery.CountAsync(),
                InStockProducts = await inventoryQuery.CountAsync(i => i.Quantity > i.LowStockThreshold),
                LowStockProducts = await inventoryQuery.CountAsync(i => i.Quantity > 0 && i.Quantity <= i.LowStockThreshold),
                OutOfStockProducts = await inventoryQuery.CountAsync(i => i.Quantity == 0),
                TodaySales = await billsQuery
                    .Where(b => b.CreatedAt.Date == today)
                    .SumAsync(b => b.Total),
                TodayTransactions = await billsQuery
                    .Where(b => b.CreatedAt.Date == today)
                    .CountAsync(),
                MonthlySales = await billsQuery
                    .Where(b => b.CreatedAt >= startOfMonth)
                    .SumAsync(b => b.Total),
                MonthlyTransactions = await billsQuery
                    .Where(b => b.CreatedAt >= startOfMonth)
                    .CountAsync()
            };

            // Low stock alerts
            dashboard.LowStockAlerts = await inventoryQuery
                .Where(i => i.Quantity <= i.LowStockThreshold)
                .OrderBy(i => i.Quantity)
                .Take(10)
                .Select(i => new LowStockAlert
                {
                    ProductId = i.ProductId,
                    ProductName = i.Product.ProductName,
                    SKU = i.Product.SKU,
                    CurrentStock = i.Quantity,
                    LowStockThreshold = i.LowStockThreshold
                })
                .ToListAsync();

            // Recent sales
            dashboard.RecentSales = await billsQuery
                .Include(b => b.Payments)
                .OrderByDescending(b => b.CreatedAt)
                .Take(10)
                .Select(b => new RecentSale
                {
                    BillId = b.BillId,
                    BillNumber = b.BillNumber,
                    Total = b.Total,
                    CreatedAt = b.CreatedAt,
                    PaymentMethod = b.Payments.Any() ? b.Payments.OrderBy(p => p.PaymentDate).First().PaymentMethod : "N/A"
                })
                .ToListAsync();

            return dashboard;
        }

        public async Task<User?> GetCurrentUserAsync(System.Security.Claims.ClaimsPrincipal userPrincipal)
        {
            var userName = userPrincipal.Identity?.Name;
            if (string.IsNullOrEmpty(userName)) return null;
            return await _context.Users
                .Include(u => u.Role)
                .Include(u => u.Store)
                .FirstOrDefaultAsync(u => u.Email == userName || u.FullName == userName);
        }
    }
}
