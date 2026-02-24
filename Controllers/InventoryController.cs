using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using pos_billing_system.Models.ViewModels;
using pos_billing_system.Services;

namespace pos_billing_system.Controllers
{
    [Authorize(Roles = "Admin,Manager")]
    public class InventoryController : Controller
    {
        private readonly IInventoryService _inventoryService;
        private readonly IProductService _productService;
        private readonly Data.PosDbContext _context;

        public InventoryController(IInventoryService inventoryService, IProductService productService, Data.PosDbContext context)
        {
            _inventoryService = inventoryService;
            _productService = productService;
            _context = context;
        }

        private async Task<int?> GetCurrentStoreIdAsync()
        {
            var userName = User.Identity?.Name;
            if (string.IsNullOrEmpty(userName)) return null;
            
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userName || u.FullName == userName);
            return user?.StoreId;
        }

        public async Task<IActionResult> Index(string? search, int? categoryId, string? status)
        {
            var storeIdClaim = User.FindFirst("StoreId");
            int? storeId = storeIdClaim != null ? int.Parse(storeIdClaim.Value) : null;
            if (User.IsInRole("Admin")) storeId = null;

            // We need to filter inventory by store. 
            // InventoryService.GetAllInventoryAsync() currently returns ALL. 
            // We should filter in memory or update service. Service update is better but given context I will filter here if Service allows filtering or filter result.
            // Let's check Service interface. Step 28 showed it takes no args.
            // I'll filter here for now to avoid changing Service signature widely if not needed, 
            // OR simpler: Update Service signature. 
            // The requirement is "Filter by User's Store (via Product)".
            
            var inventory = await _inventoryService.GetAllInventoryAsync();
            
            if (storeId.HasValue)
            {
                inventory = inventory.Where(i => i.Product!.StoreId == storeId.Value).ToList();
            }
            var categories = await _productService.GetAllCategoriesAsync();

            // Apply filters
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.ToLower();
                inventory = inventory.Where(i =>
                    i.Product!.ProductName.ToLower().Contains(search) ||
                    i.Product.SKU.ToLower().Contains(search)).ToList();
            }

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                inventory = inventory.Where(i => i.Product!.CategoryId == categoryId.Value).ToList();
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                switch (status.ToLower())
                {
                    case "instock":
                        inventory = inventory.Where(i => i.Quantity > i.LowStockThreshold).ToList();
                        break;
                    case "lowstock":
                        inventory = inventory.Where(i => i.Quantity > 0 && i.Quantity <= i.LowStockThreshold).ToList();
                        break;
                    case "outofstock":
                        inventory = inventory.Where(i => i.Quantity == 0).ToList();
                        break;
                }
            }

            ViewBag.Categories = new SelectList(categories, "CategoryId", "CategoryName", categoryId);
            ViewBag.Search = search;
            ViewBag.Status = status;

            // Stats
            var allInventory = await _inventoryService.GetAllInventoryAsync(storeId);
            ViewBag.TotalStock = allInventory.Sum(i => i.Quantity);
            ViewBag.LowStockCount = allInventory.Count(i => i.IsLowStock);
            ViewBag.OutOfStockCount = allInventory.Count(i => i.IsOutOfStock);

            return View(inventory);
        }

        [HttpGet]
        public async Task<IActionResult> Restock(int id)
        {
            var storeId = await GetCurrentStoreIdAsync();
            var product = await _productService.GetProductByIdAsync(id);
            if (product == null) return NotFound();
             if (storeId.HasValue && product.StoreId != storeId.Value) return Forbid();

            var model = new RestockViewModel
            {
                ProductId = product.ProductId,
                ProductName = product.ProductName,
                SKU = product.SKU,
                ImageUrl = product.ImageUrl,
                CurrentStock = product.Inventory?.Quantity ?? 0,
                LowStockAlert = product.Inventory?.LowStockThreshold ?? 10,
                StockToAdd = 50
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restock(RestockViewModel model)
        {
             var storeId = await GetCurrentStoreIdAsync();
            var productCheck = await _productService.GetProductByIdAsync(model.ProductId);
             if (productCheck == null) return NotFound();
            if (storeId.HasValue && productCheck.StoreId != storeId.Value) return Forbid();

            if (ModelState.IsValid)
            {
                var result = await _inventoryService.RestockAsync(model.ProductId, model.StockToAdd, model.Note);
                if (result)
                {
                    TempData["Success"] = "Stock level updated successfully";
                    return RedirectToAction(nameof(RestockSuccess), new { id = model.ProductId, added = model.StockToAdd, note = model.Note });
                }
                ModelState.AddModelError(string.Empty, "Failed to update stock");
            }

            // Reload product info
            var product = await _productService.GetProductByIdAsync(model.ProductId);
            if (product != null)
            {
                model.ProductName = product.ProductName;
                model.SKU = product.SKU;
                model.ImageUrl = product.ImageUrl;
                model.CurrentStock = product.Inventory?.Quantity ?? 0;
                model.LowStockAlert = product.Inventory?.LowStockThreshold ?? 10;
            }

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> RestockSuccess(int id, int added, string? note)
        {
             var storeId = await GetCurrentStoreIdAsync();
            var product = await _productService.GetProductByIdAsync(id);
            if (product == null) return NotFound();
            if (storeId.HasValue && product.StoreId != storeId.Value) return Forbid();

            ViewBag.StockAdded = added;
            ViewBag.Note = note;
            ViewBag.PreviousStock = (product.Inventory?.Quantity ?? 0) - added;

            var model = new RestockViewModel
            {
                ProductId = product.ProductId,
                ProductName = product.ProductName,
                SKU = product.SKU,
                ImageUrl = product.ImageUrl,
                CurrentStock = product.Inventory?.Quantity ?? 0,
                LowStockAlert = product.Inventory?.LowStockThreshold ?? 10
            };

            return View(model);
        }

        public async Task<IActionResult> LowStock()
        {
            var storeId = await GetCurrentStoreIdAsync();
            var inventory = await _inventoryService.GetLowStockItemsAsync(storeId);
            return View(inventory);
        }

        public async Task<IActionResult> OutOfStock()
        {
            var storeId = await GetCurrentStoreIdAsync();
            var inventory = await _inventoryService.GetOutOfStockItemsAsync(storeId);
            return View(inventory);
        }

        [HttpGet]
        public async Task<IActionResult> History(int id)
        {
            var product = await _productService.GetProductByIdAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            var logs = await _inventoryService.GetStockLogsAsync(id);
            ViewBag.Product = product;
            return View(logs);
        }
    }
}
