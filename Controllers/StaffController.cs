using System;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using pos_billing_system.Data;
using pos_billing_system.Models;

namespace pos_billing_system.Controllers
{
    [Authorize(Roles = "Admin,Manager")]
    public class StaffController : Controller
    {
        private readonly PosDbContext _context;

        public StaffController(PosDbContext context)
        {
            _context = context;
        }

        private async Task<User?> GetCurrentUserAsync()
        {
            var userName = User.Identity?.Name;
            if (string.IsNullOrEmpty(userName)) return null;
            return await _context.Users.Include(u => u.Role).Include(u => u.Store).FirstOrDefaultAsync(u => u.Email == userName || u.FullName == userName); // Adjust based on login claim being Email or specific field
        }

        public async Task<IActionResult> Index()
        {
            var currentUser = await GetCurrentUserAsync();
            if (currentUser == null) return Forbid();

            var query = _context.Users.Include(u => u.Role).Include(u => u.Store).AsQueryable();

            if (currentUser.Role.RoleName == "Manager")
            {
                // Manager sees only staff in their store
                query = query.Where(u => u.StoreId == currentUser.StoreId && u.UserId != currentUser.UserId);
            }
            else
            {
                // Admin sees all
            }

            var staff = await query.OrderBy(u => u.FullName).ToListAsync();
            return View(staff);
        }

        public IActionResult Create()
        {
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value; // Get current user's role
            
            IQueryable<Role> rolesQuery = _context.Roles;

            if (userRole == "Manager")
            {
                 // Managers can only create 'Cashier' or 'Staff', NOT 'Admin' or 'Manager'
                 rolesQuery = rolesQuery.Where(r => r.RoleName != "Admin" && r.RoleName != "Manager");
            }
            else if (userRole == "Admin")
            {
                ViewBag.StoreId = new SelectList(_context.Stores.Where(s => s.IsActive), "StoreId", "StoreName");
            }

            ViewBag.RoleId = new SelectList(rolesQuery, "RoleId", "RoleName");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("FullName,Email,PasswordHash,RoleId,StoreId,RazorpayKeyId,RazorpayKeySecret")] User user, string? newStoreName, string? newStoreGst)
        {
            var currentUser = await GetCurrentUserAsync();
            
            // 0. Handle Store Assignment for Admin creating Manager/Cashier
            if (User.IsInRole("Admin") && !string.IsNullOrWhiteSpace(newStoreName))
            {
                // Check if store exists
                var existingStore = await _context.Stores.FirstOrDefaultAsync(s => s.StoreName.ToLower() == newStoreName.ToLower());
                if (existingStore != null)
                {
                    user.StoreId = existingStore.StoreId;
                }
                else
                {
                    // Create new store
                    var newStore = new Store
                    {
                        StoreName = newStoreName,
                        GstNumber = newStoreGst,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.Stores.Add(newStore);
                    await _context.SaveChangesAsync();
                    user.StoreId = newStore.StoreId;
                }
            }
            
            // 1. Assign StoreId for Managers/Staff
            if (currentUser?.StoreId != null)
            {
                user.StoreId = currentUser.StoreId;
                ModelState.Remove("StoreId"); // Remove if it was causing issues, though strictly int? shouldn't unless required
            }

            // 2. Remove Navigation Properties from Validation
            // These are not bound by the form and will cause ModelState.IsValid to be false
            ModelState.Remove("Role");
            ModelState.Remove("Store");

            // 3. Custom Password Validation (if Model binding didn't catch it or for extra safety)
            if (string.IsNullOrEmpty(user.PasswordHash))
            {
                ModelState.AddModelError("PasswordHash", "Password is required");
            }

            if (ModelState.IsValid)
            {
                // Store password in PLAIN TEXT as per user requirement
                // Note: PasswordHash property is used for plain text storage here
                
                user.CreatedAt = DateTime.UtcNow;
                _context.Add(user);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Staff member added successfully!";
                return RedirectToAction(nameof(Index));
            }

            // DEBUG: Log validation errors
            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
            Console.WriteLine("Staff Create Validation Errors: " + string.Join(", ", errors));

            // Reload roles if validation fails
             var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
             IQueryable<Role> rolesQueryReload = _context.Roles;
             if (userRole == "Manager")
             {
                 rolesQueryReload = rolesQueryReload.Where(r => r.RoleName != "Admin" && r.RoleName != "Manager");
             }
             else if (userRole == "Admin")
             {
                 ViewBag.StoreId = new SelectList(_context.Stores.Where(s => s.IsActive), "StoreId", "StoreName", user.StoreId);
             }
             
            ViewBag.RoleId = new SelectList(rolesQueryReload, "RoleId", "RoleName", user.RoleId);
            return View(user);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            var userRole = User.FindFirst(ClaimTypes.Role)?.Value; 
            IQueryable<Role> rolesQuery = _context.Roles;

            if (userRole == "Manager")
            {
                 // Managers can only assign 'Cashier' or 'Staff'
                 rolesQuery = rolesQuery.Where(r => r.RoleName != "Admin" && r.RoleName != "Manager");
            }
            else if (userRole == "Admin")
            {
                ViewBag.StoreId = new SelectList(_context.Stores.Where(s => s.IsActive), "StoreId", "StoreName", user.StoreId);
            }

            ViewBag.RoleId = new SelectList(rolesQuery, "RoleId", "RoleName", user.RoleId);
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("UserId,FullName,Email,RoleId,StoreId,RazorpayKeyId,RazorpayKeySecret,IsActive")] User user)
        {
            if (id != user.UserId) return NotFound();

            // Remove navigation properties that cause validation failures
            ModelState.Remove("Role");
            ModelState.Remove("Store");
            ModelState.Remove("PasswordHash"); // Not updating password here, so ignore validation

            if (ModelState.IsValid)
            {
                try
                {
                    var existingUser = await _context.Users.FindAsync(id);
                    existingUser.FullName = user.FullName;
                    existingUser.Email = user.Email;
                    
                    // Allow Admin to change Store (via StoreId from form if we add it, or logic)
                    // Current Edit view doesn't show StoreId. 
                    // If we want to allow changing store, we should add it to View and Bind.
                    // For now, preserving existing behavior or updating if provided.
                    if (User.IsInRole("Admin") && user.StoreId.HasValue)
                    {
                        existingUser.StoreId = user.StoreId;
                    }
                    
                    existingUser.RoleId = user.RoleId;
                    existingUser.RazorpayKeyId = user.RazorpayKeyId;
                    existingUser.RazorpayKeySecret = user.RazorpayKeySecret;
                    existingUser.IsActive = user.IsActive;
                    
                    // Note: We are NOT updating PasswordHash here. 
                    // If password change is needed, it should be a separate field/action or checked here.
                    
                    _context.Update(existingUser);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Staff updated successfully!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!UserExists(user.UserId)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
            IQueryable<Role> rolesQueryReload = _context.Roles;
            if (userRole == "Manager")
            {
                 rolesQueryReload = rolesQueryReload.Where(r => r.RoleName != "Admin" && r.RoleName != "Manager");
            }
            else if (userRole == "Admin")
            {
                ViewBag.StoreId = new SelectList(_context.Stores.Where(s => s.IsActive), "StoreId", "StoreName", user.StoreId);
            }
            ViewBag.RoleId = new SelectList(rolesQueryReload, "RoleId", "RoleName", user.RoleId);
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Manager")] // Allow Admin and Manager
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _context.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.UserId == id);
            if (user == null) return NotFound();

            // Prevent deleting yourself
            var currentUser = await GetCurrentUserAsync();
            if (currentUser != null && currentUser.UserId == id)
            {
                TempData["Error"] = "You cannot delete yourself.";
                return RedirectToAction(nameof(Index));
            }

            // Manager Restriction: Cannot delete Admin or other Managers
            if (User.IsInRole("Manager"))
            {
                if (user.Role.RoleName == "Admin" || user.Role.RoleName == "Manager")
                {
                    TempData["Error"] = "Managers cannot delete Admins or other Managers.";
                    return RedirectToAction(nameof(Index));
                }
            }

            try 
            {
                // Find and delete all bills created by this user to satisfy the foreign key constraint
                var associatedBills = await _context.Bills.Where(b => b.UserId == id).ToListAsync();
                if (associatedBills.Any())
                {
                    _context.Bills.RemoveRange(associatedBills);
                }

                _context.Users.Remove(user);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Staff member and their associated records were permanently deleted.";
            }
            catch (Exception)
            {
                 TempData["Error"] = "An error occurred while trying to delete the staff member.";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool UserExists(int id)
        {
            return _context.Users.Any(e => e.UserId == id);
        }
    }
}
