using Microsoft.EntityFrameworkCore;
using pos_billing_system.Data;
using pos_billing_system.Models.ViewModels;

namespace pos_billing_system.Services
{
    public class ReportService(PosDbContext context) : IReportService
    {
        private readonly PosDbContext _context = context;

        public async Task<SalesReportViewModel> GetSalesReportAsync(DateTime startDate, DateTime endDate, int? storeId = null)
        {
            var query = _context.Bills
                .Include(b => b.BillItems)
                .ThenInclude(bi => bi.Product)
                .ThenInclude(p => p.Category)
                .Include(b => b.Payments)
                .Include(b => b.User)
                .Where(b => b.CreatedAt.Date >= startDate.Date && b.CreatedAt.Date <= endDate.Date)
                .AsQueryable();

            if (storeId.HasValue)
            {
                query = query.Where(b => b.User.StoreId == storeId.Value);
            }

            var bills = await query
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            // Sales by payment method
            // Refactored to flatten multiple payments for accurate stats
            var salesByPaymentMethod = bills
                .SelectMany(b => b.Payments)
                .GroupBy(p => p.PaymentMethod)
                .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));

            // Sales by category
            var salesByCategory = bills
                .SelectMany(b => b.BillItems)
                .Where(bi => bi.Product?.Category != null)
                .GroupBy(bi => bi.Product!.Category!.CategoryName)
                .ToDictionary(g => g.Key, g => g.Sum(bi => bi.Total));

            var report = new SalesReportViewModel
            {
                StartDate = startDate,
                EndDate = endDate,
                TotalSales = bills.Sum(b => b.Total),
                TotalTransactions = bills.Count,
                Items = [.. bills.Select(b => new SalesReportItem
                {
                    BillId = b.BillId,
                    BillNumber = b.BillNumber,
                    Date = b.CreatedAt,
                    Subtotal = b.Subtotal,
                    Tax = b.Tax,
                    Total = b.Total,
                    PaymentMethod = b.Payments.Count > 0 ? string.Join(", ", b.Payments.Select(p => p.PaymentMethod).Distinct()) : "N/A",
                    Cashier = b.User?.FullName ?? "N/A",
                    ItemCount = b.BillItems.Sum(bi => bi.Quantity)
                })],
                SalesByPaymentMethod = salesByPaymentMethod,
                SalesByCategory = salesByCategory
            };

            return report;
        }

        public async Task<SalesReportViewModel> GetDailySalesReportAsync(DateTime date, int? storeId = null)
        {
            return await GetSalesReportAsync(date.Date, date.Date, storeId);
        }

        public async Task<SalesReportViewModel> GetMonthlySalesReportAsync(int year, int month, int? storeId = null)
        {
            var startDate = new DateTime(year, month, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1);
            return await GetSalesReportAsync(startDate, endDate, storeId);
        }

        public async Task<StockReportViewModel> GetStockReportAsync(int? storeId = null)
        {
            var query = _context.Inventories
                .Include(i => i.Product)
                .ThenInclude(p => p.Category)
                .AsQueryable();

            if (storeId.HasValue)
            {
                query = query.Where(i => i.Product.StoreId == storeId.Value);
            }

            var inventory = await query.ToListAsync();

            var report = new StockReportViewModel
            {
                TotalProducts = inventory.Count,
                TotalStock = inventory.Sum(i => i.Quantity),
                TotalStockValue = inventory.Sum(i => i.Quantity * i.Product.Price),
                LowStockCount = inventory.Count(i => i.Quantity > 0 && i.Quantity <= i.LowStockThreshold),
                OutOfStockCount = inventory.Count(i => i.Quantity == 0),
                Items = [.. inventory.Select(i => new StockReportItem
                {
                    ProductId = i.ProductId,
                    ProductName = i.Product.ProductName,
                    SKU = i.Product.SKU,
                    Category = i.Product.Category.CategoryName,
                    Quantity = i.Quantity,
                    LowStockThreshold = i.LowStockThreshold,
                    Price = i.Product.Price,
                    Status = i.StockStatus
                }).OrderBy(i => i.Quantity)]
            };

            return report;
        }

        public async Task<StockReportViewModel> GetLowStockReportAsync(int? storeId = null)
        {
            var query = _context.Inventories
                .Include(i => i.Product)
                .ThenInclude(p => p.Category)
                .Where(i => i.Quantity <= i.LowStockThreshold)
                .AsQueryable();

            if (storeId.HasValue)
            {
                query = query.Where(i => i.Product.StoreId == storeId.Value);
            }

            var inventory = await query.ToListAsync();

            var report = new StockReportViewModel
            {
                TotalProducts = inventory.Count,
                TotalStock = inventory.Sum(i => i.Quantity),
                TotalStockValue = inventory.Sum(i => i.Quantity * i.Product.Price),
                LowStockCount = inventory.Count(i => i.Quantity > 0),
                OutOfStockCount = inventory.Count(i => i.Quantity == 0),
                Items = [.. inventory.Select(i => new StockReportItem
                {
                    ProductId = i.ProductId,
                    ProductName = i.Product.ProductName,
                    SKU = i.Product.SKU,
                    Category = i.Product.Category.CategoryName,
                    Quantity = i.Quantity,
                    LowStockThreshold = i.LowStockThreshold,
                    Price = i.Product.Price,
                    Status = i.StockStatus
                }).OrderBy(i => i.Quantity)]
            };

            return report;
        }
    }
}
