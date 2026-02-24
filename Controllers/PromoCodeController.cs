using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using pos_billing_system.Data;
using pos_billing_system.Models;
using System.Security.Claims;

namespace pos_billing_system.Controllers
{
    [Authorize(Roles = "Admin,Manager")]
    public class PromoCodeController : Controller
    {
        private readonly PosDbContext _context;

        public PromoCodeController(PosDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var query = _context.PromoCodes.AsQueryable();

            // Store Scoping
            if (User.IsInRole("Manager"))
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                var userStore = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
                if (userStore?.StoreId != null)
                {
                    // Manager sees their own codes + Global codes
                    query = query.Where(p => p.StoreId == userStore.StoreId || p.StoreId == null);
                }
            }

            var codes = await query
                .Include(p => p.Store) // Optional display
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
            return View(codes);
        }

        public IActionResult Create()
        {
            // Populate ViewBag for dropdowns if needed (Categories, Products)
            ViewBag.Categories = _context.Categories.ToList();
            ViewBag.Products = _context.Products.Where(p => p.IsActive).ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PromoCode promo)
        {
            if (ModelState.IsValid)
            {
                if (await _context.PromoCodes.AnyAsync(p => p.Code == promo.Code))
                {
                    ModelState.AddModelError("Code", "Promo Code already exists.");
                }
                else
                {
                    // Basic validation logic logic
                    if (promo.Scope == "Category" && promo.TargetId == null)
                        ModelState.AddModelError("TargetId", "Category must be selected.");
                    if (promo.Scope == "Product" && promo.TargetId == null)
                        ModelState.AddModelError("TargetId", "Product must be selected.");

                    if (ModelState.IsValid)
                    {
                        promo.UsageCount = 0;
                        promo.CreatedAt = DateTime.UtcNow;
                        // Ensure UTC dates
                        promo.StartDate = DateTime.SpecifyKind(promo.StartDate, DateTimeKind.Utc);
                        promo.EndDate = DateTime.SpecifyKind(promo.EndDate, DateTimeKind.Utc);

                        // Assign StoreId for Managers
                        if (User.IsInRole("Manager"))
                        {
                            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                            var user = await _context.Users.FindAsync(userId);
                            promo.StoreId = user?.StoreId;
                        }
                        // Admins keep StoreId null (Global) by default, or we could add UI to select store.
                        // For now, assume Admin = Global.

                        _context.Add(promo);
                        await _context.SaveChangesAsync();
                        return RedirectToAction(nameof(Index));
                    }
                }
            }
            ViewBag.Categories = _context.Categories.ToList();
            ViewBag.Products = _context.Products.Where(p => p.IsActive).ToList();
            return View(promo);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var promo = await _context.PromoCodes.FindAsync(id);
            if (promo == null) return NotFound();

            ViewBag.Categories = _context.Categories.ToList();
            ViewBag.Products = _context.Products.Where(p => p.IsActive).ToList();
            return View(promo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PromoCode promo)
        {
            if (id != promo.PromoId) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var existing = await _context.PromoCodes.AsNoTracking().FirstOrDefaultAsync(p => p.PromoId == id);
                    if (existing == null) return NotFound();

                    // Keep some fields immutable or managed carefully
                    promo.UsageCount = existing.UsageCount;
                    promo.CreatedAt = existing.CreatedAt;
                     // Ensure UTC dates
                    promo.StartDate = DateTime.SpecifyKind(promo.StartDate, DateTimeKind.Utc);
                    promo.EndDate = DateTime.SpecifyKind(promo.EndDate, DateTimeKind.Utc);
                    
                    // Maintain Store Scoping on edit
                    promo.StoreId = existing.StoreId;

                    _context.Update(promo);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await _context.PromoCodes.AnyAsync(p => p.PromoId == id)) return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Categories = _context.Categories.ToList();
            ViewBag.Products = _context.Products.Where(p => p.IsActive).ToList();
            return View(promo);
        }

        [HttpPost]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var promo = await _context.PromoCodes.FindAsync(id);
            if (promo == null) return NotFound();

            promo.IsActive = !promo.IsActive;
            await _context.SaveChangesAsync();
            return Json(new { success = true, isActive = promo.IsActive });
        }
    }
}
