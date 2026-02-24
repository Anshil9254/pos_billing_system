using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using pos_billing_system.Services;

namespace pos_billing_system.Controllers
{
    [Authorize(Roles = "Admin,Manager")]
    public class ReportController : Controller
    {
        private readonly IReportService _reportService;
        private readonly Data.PosDbContext _context;

        public ReportController(IReportService reportService, Data.PosDbContext context)
        {
            _reportService = reportService;
            _context = context;
        }

        private async Task<int?> GetCurrentStoreIdAsync()
        {
            var userName = User.Identity?.Name;
            if (string.IsNullOrEmpty(userName)) return null;
            
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userName || u.FullName == userName);
            return user?.StoreId;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Daily(DateTime? date, int? storeId)
        {
            var storeIdClaim = User.FindFirst("StoreId");
            int? userStoreId = storeIdClaim != null ? int.Parse(storeIdClaim.Value) : null;

            if (!User.IsInRole("Admin"))
            {
                storeId = userStoreId;
            }
            else
            {
                ViewBag.Stores = new SelectList(await _context.Stores.ToListAsync(), "StoreId", "StoreName", storeId);
            }

            var reportDate = date ?? DateTime.Today;
            var report = await _reportService.GetDailySalesReportAsync(reportDate, storeId);
            ViewBag.ReportDate = reportDate;
            ViewBag.CurrentStoreId = storeId;
            return View(report);
        }

        [HttpGet]
        public async Task<IActionResult> Monthly(int? year, int? month, int? storeId)
        {
            var storeIdClaim = User.FindFirst("StoreId");
            int? userStoreId = storeIdClaim != null ? int.Parse(storeIdClaim.Value) : null;

            if (!User.IsInRole("Admin"))
            {
                storeId = userStoreId;
            }
            else
            {
                ViewBag.Stores = new SelectList(await _context.Stores.ToListAsync(), "StoreId", "StoreName", storeId);
            }

            var reportYear = year ?? DateTime.Today.Year;
            var reportMonth = month ?? DateTime.Today.Month;
            var report = await _reportService.GetMonthlySalesReportAsync(reportYear, reportMonth, storeId);
            ViewBag.Year = reportYear;
            ViewBag.Month = reportMonth;
            ViewBag.CurrentStoreId = storeId;
            return View(report);
        }

        [HttpGet]
        public async Task<IActionResult> Custom(DateTime? startDate, DateTime? endDate, int? storeId)
        {
            var storeIdClaim = User.FindFirst("StoreId");
            int? userStoreId = storeIdClaim != null ? int.Parse(storeIdClaim.Value) : null;

            if (!User.IsInRole("Admin"))
            {
                storeId = userStoreId;
            }
            else
            {
                ViewBag.Stores = new SelectList(await _context.Stores.ToListAsync(), "StoreId", "StoreName", storeId);
            }

            var start = startDate ?? DateTime.Today.AddDays(-30);
            var end = endDate ?? DateTime.Today;
            var report = await _reportService.GetSalesReportAsync(start, end, storeId);
            ViewBag.StartDate = start;
            ViewBag.EndDate = end;
            ViewBag.CurrentStoreId = storeId;
            return View(report);
        }

        [HttpGet]
        public async Task<IActionResult> Stock(int? storeId)
        {
            var storeIdClaim = User.FindFirst("StoreId");
            int? userStoreId = storeIdClaim != null ? int.Parse(storeIdClaim.Value) : null;

            if (!User.IsInRole("Admin"))
            {
                storeId = userStoreId;
            }
            else
            {
                ViewBag.Stores = new SelectList(await _context.Stores.ToListAsync(), "StoreId", "StoreName", storeId);
            }

            var report = await _reportService.GetStockReportAsync(storeId);
            ViewBag.CurrentStoreId = storeId;
            return View(report);
        }

        [HttpGet]
        public async Task<IActionResult> LowStock(int? storeId)
        {
            var storeIdClaim = User.FindFirst("StoreId");
            int? userStoreId = storeIdClaim != null ? int.Parse(storeIdClaim.Value) : null;

            if (!User.IsInRole("Admin"))
            {
                storeId = userStoreId;
            }
            else
            {
                ViewBag.Stores = new SelectList(await _context.Stores.ToListAsync(), "StoreId", "StoreName", storeId);
            }

            var report = await _reportService.GetLowStockReportAsync(storeId);
            ViewBag.CurrentStoreId = storeId;
            return View(report);
        }
    }
}
