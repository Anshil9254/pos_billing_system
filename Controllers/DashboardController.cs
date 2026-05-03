using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pos_billing_system.Services;
using pos_billing_system.Models.ViewModels;

namespace pos_billing_system.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly IInventoryService _inventoryService;
        private readonly IPdfService _pdfService;

        public DashboardController(IInventoryService inventoryService, IPdfService pdfService)
        {
            _inventoryService = inventoryService;
            _pdfService = pdfService;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _inventoryService.GetCurrentUserAsync(User);
            if (user == null) return Forbid();

            DashboardViewModel dashboard;
            
            if (user.Role.RoleName == "Admin")
            {
                // Admin sees all
                dashboard = await _inventoryService.GetDashboardDataAsync();
            }
            else if (user.Role.RoleName == "Manager")
            {
                // Manager sees store data
                dashboard = await _inventoryService.GetDashboardDataAsync(user.StoreId);
                return View("Manager", dashboard);
            }
            else // Cashier
            {
                 // Cashier sees personal stats (or limited store view for now)
                 dashboard = await _inventoryService.GetDashboardDataAsync(user.StoreId);
                 
                 return View("Cashier", dashboard);
            }

            return View(dashboard);
        }

        [HttpGet]
        public async Task<IActionResult> ExportReport()
        {
            var user = await _inventoryService.GetCurrentUserAsync(User);
            if (user == null) return Forbid();

            DashboardViewModel dashboard;

            if (user.Role.RoleName == "Admin")
            {
                dashboard = await _inventoryService.GetDashboardDataAsync();
            }
            else
            {
                dashboard = await _inventoryService.GetDashboardDataAsync(user.StoreId);
            }

            var pdf = _pdfService.GenerateDashboardReportPdf(dashboard);
            return File(pdf, "application/pdf", $"Dashboard_Report_{DateTime.Today:yyyy-MM-dd}.pdf");
        }
    }
}
