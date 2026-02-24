using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using pos_billing_system.Data;
using pos_billing_system.Models;
using pos_billing_system.Models.ViewModels;

namespace pos_billing_system.Controllers
{
    [Authorize(Roles = "Admin")]
    public class StoreController : Controller
    {
        private readonly PosDbContext _context;

        public StoreController(PosDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var stores = await _context.Stores
                .Include(s => s.Users)
                    .ThenInclude(u => u.Role)
                .ToListAsync();
            return View(stores);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(StoreViewModel model)
        {
            if (ModelState.IsValid)
            {
                // 1. Create Store
                var store = new Store
                {
                    StoreName = model.StoreName,
                    Address = model.Address,
                    ContactNumber = model.ContactNumber,
                    RazorpayKeyId = model.RazorpayKeyId,
                    RazorpayKeySecret = model.RazorpayKeySecret,
                    GstNumber = model.GstNumber,
                    IsActive = model.IsActive,
                    CreatedAt = DateTime.UtcNow
                };
                _context.Stores.Add(store);
                await _context.SaveChangesAsync(); // Save to get StoreId

                // 2. Create Manager
                var managerRole = await _context.Roles.FirstOrDefaultAsync(r => r.RoleName == "Manager");
                if (managerRole != null)
                {
                    var manager = new User
                    {
                        FullName = model.ManagerName,
                        Email = model.ManagerEmail,
                        PasswordHash = model.ManagerPassword, // Plain text as per requirement
                        RoleId = managerRole.RoleId,
                        StoreId = store.StoreId,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.Users.Add(manager);
                    await _context.SaveChangesAsync();
                }

                TempData["Success"] = "Store and Manager created successfully!";
                return RedirectToAction(nameof(Index));
            }
            return View(model);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var store = await _context.Stores.FindAsync(id);
            if (store == null) return NotFound();

            return View(store);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Store store)
        {
            if (id != store.StoreId) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var existing = await _context.Stores.FindAsync(id);
                    if (existing == null) return NotFound();

                    existing.StoreName = store.StoreName;
                    existing.Address = store.Address;
                    existing.ContactNumber = store.ContactNumber;
                    existing.RazorpayKeyId = store.RazorpayKeyId;
                    existing.RazorpayKeySecret = store.RazorpayKeySecret;
                    existing.GstNumber = store.GstNumber;
                    existing.IsActive = store.IsActive;

                   _context.Update(existing);
                   await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!StoreExists(store.StoreId)) return NotFound();
                    else throw;
                }
                TempData["Success"] = "Store updated successfully!";
                return RedirectToAction(nameof(Index));
            }
            return View(store);
        }

        private bool StoreExists(int id)
        {
            return _context.Stores.Any(e => e.StoreId == id);
        }
    }
}
