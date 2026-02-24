using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using pos_billing_system.Data;
using pos_billing_system.Models;
using pos_billing_system.Models.ViewModels;
using System.Security.Claims;

namespace pos_billing_system.Controllers
{
    [Authorize]
    public class BnplController : Controller
    {
        private readonly PosDbContext _context;
        private readonly Services.IBillingService _billingService;

        public BnplController(PosDbContext context, Services.IBillingService billingService)
        {
            _context = context;
            _billingService = billingService;
        }

        public async Task<IActionResult> Index()
        {
            if (User.IsInRole("Admin"))
            {
                var unpaidBills = await _context.Bills
                    .Include(b => b.Customer)
                    .Include(b => b.User)
                    .ThenInclude(u => u.Store)
                    .Where(b => b.Balance > 0 && b.CustomerId != null)
                    .ToListAsync();
                
                var adminCustomers = unpaidBills
                    .GroupBy(b => new { b.CustomerId, b.Customer, b.User.StoreId, b.User.Store })
                    .Select(g => new BnplCustomerViewModel
                    {
                        Customer = g.Key.Customer!,
                        TotalDebt = g.Sum(x => x.Balance),
                        StoreId = g.Key.StoreId,
                        StoreName = g.Key.Store?.StoreName ?? "Unknown Store"
                    })
                    .OrderBy(x => x.StoreName)
                    .ThenByDescending(x => x.TotalDebt)
                    .ToList();
                
                return View(adminCustomers);
            }

            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdStr, out int userId)) return Unauthorized();

            var store = await _billingService.GetStoreByUserIdAsync(userId);
            if (store == null) return View(new List<BnplCustomerViewModel>());

            // Get customers who have unpaid bills for this specific store
            var customers = await _context.Customers
                .Include(c => c.Bills.Where(b => b.User.StoreId == store.StoreId && b.Balance > 0))
                .Where(c => c.Bills.Any(b => b.User.StoreId == store.StoreId && b.Balance > 0))
                .ToListAsync();

            var debtorCustomers = customers
                .Select(c => new BnplCustomerViewModel
                {
                    Customer = c,
                    TotalDebt = c.Bills.Sum(b => b.Balance), // Bills are already filtered via Include
                    StoreId = store.StoreId,
                    StoreName = store.StoreName
                })
                .OrderByDescending(x => x.TotalDebt)
                .ToList();

            return View(debtorCustomers);
        }

        [HttpGet]
        public async Task<IActionResult> CustomerDetails(int id, int? storeId = null)
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdStr, out int userId)) return Unauthorized();

            var userStore = await _billingService.GetStoreByUserIdAsync(userId);

            int? targetStoreId = null;

            if (User.IsInRole("Admin"))
            {
                targetStoreId = storeId;
            }
            else
            {
                if (userStore == null) return NotFound("Store not found for the current user.");
                targetStoreId = userStore.StoreId;
            }

            var query = _context.Customers.AsQueryable();
            if (targetStoreId.HasValue) 
            {
                query = query.Include(c => c.Bills.Where(b => b.User.StoreId == targetStoreId.Value))
                             .ThenInclude(b => b.Payments);
            }
            else 
            {
                query = query.Include(c => c.Bills)
                             .ThenInclude(b => b.Payments);
            }

            var customer = await query.FirstOrDefaultAsync(c => c.CustomerId == id);

            if (customer == null) return NotFound();

            string? razorpayKeyId = null;
            string? storeName = "Admin View";

            if (targetStoreId.HasValue)
            {
                var storeContext = await _context.Stores.FindAsync(targetStoreId.Value);
                if (storeContext != null)
                {
                    storeName = storeContext.StoreName;
                    razorpayKeyId = storeContext.RazorpayKeyId;
                    if (string.IsNullOrEmpty(razorpayKeyId))
                    {
                        var manager = await _context.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.StoreId == targetStoreId.Value && u.Role.RoleName == "Manager");
                        razorpayKeyId = manager?.RazorpayKeyId;
                    }
                }
            }

            if (!string.IsNullOrEmpty(razorpayKeyId))
            {
                ViewBag.RazorpayKeyId = razorpayKeyId;
            }
            ViewBag.StoreName = storeName;

            return View(customer);
        }
        [HttpPost]
        // [Authorize(Roles = "Admin,Manager")] // Removed strict role check to allow Cashiers
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SettlePayment(int billId, decimal amount, string paymentMethod, string? razorpayPaymentId)
        {
            // Validation: Cashiers can ONLY do Cash settlement
            if (!User.IsInRole("Admin") && !User.IsInRole("Manager"))
            {
                if (paymentMethod != "Cash")
                {
                    return Json(new { success = false, message = "Cashiers are restricted to Cash settlements only." });
                }
            }
            try
            {
                // If Method is UPI/Card, ensure we have a transaction ID (if integrating strict checks)
                // For now, pass it through.
                await _billingService.SettleBillAsync(billId, amount, paymentMethod, razorpayPaymentId);
                return Json(new { success = true, message = "Payment settled successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}
