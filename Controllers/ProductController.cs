using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using pos_billing_system.Models.ViewModels;
using pos_billing_system.Services;
using pos_billing_system.Models;

namespace pos_billing_system.Controllers
{
    [Authorize(Roles = "Admin,Manager")]
    [Authorize(Roles = "Admin,Manager")]
    public class ProductController(IProductService productService, Data.PosDbContext context) : Controller
    {
        private readonly IProductService _productService = productService;
        private readonly Data.PosDbContext _context = context;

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

            // If Admin, they see all (storeId passed is null for service if we want all, 
            // OR we can default to their store if they have one. 
            // User request: Admin Views All Reports (To Do), Manages Shared/Global Catalogs or All Store Products.
            // So if Admin, storeId remains null (View All).
            // If Manager, storeId is set (View Own).
            if (User.IsInRole("Admin"))
            {
                storeId = null; 
            }

            var products = await _productService.SearchProductsAsync(search, categoryId, status, storeId);
            var categories = await _productService.GetAllCategoriesAsync();

            // Fetch stores for filter (Admin only or all?) - Admin needs it.
            if (User.IsInRole("Admin"))
            {
                ViewBag.Stores = new SelectList(await _productService.GetAllStoresAsync(), "StoreId", "StoreName");
            }

            ViewBag.Categories = new SelectList(categories, "CategoryId", "CategoryName", categoryId);
            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.CategoryId = categoryId;
            ViewBag.StoreId = storeId; // For keeping filter selected

            // Calculate stats (Filtered by store)
            var allProducts = await _productService.GetAllProductsAsync(storeId);
            ViewBag.TotalProducts = allProducts.Count;
            ViewBag.InStockCount = allProducts.Count(p => p.Inventory != null && p.Inventory.Quantity > p.Inventory.LowStockThreshold);
            ViewBag.LowStockCount = allProducts.Count(p => p.Inventory != null && p.Inventory.Quantity > 0 && p.Inventory.Quantity <= p.Inventory.LowStockThreshold);
            ViewBag.OutOfStockCount = allProducts.Count(p => p.Inventory == null || p.Inventory.Quantity == 0);

            return View(products);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var categories = await _productService.GetAllCategoriesAsync();
            ViewBag.Categories = new SelectList(categories, "CategoryId", "CategoryName");
            return View(new ProductViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductViewModel model)
        {
            var storeId = await GetCurrentStoreIdAsync();

            if (ModelState.IsValid)
            {
                // Set StoreId
                var storeIdClaim = User.FindFirst("StoreId");
                int? userStoreId = storeIdClaim != null ? int.Parse(storeIdClaim.Value) : null;
                
                // If Manager, enforce their store. If Admin, use provided StoreId (if any) or NULL (Global)
                if (!User.IsInRole("Admin"))
                {
                    model.StoreId = userStoreId;
                }

                // Check SKU Uniqueness
                // If Manager (single store), check if exists in that store.
                // If Admin (global), check if exists globally? Or just rely on service to skip duplicates?
                // Service CreateProductAsync skips duplicates per store. 
                // However, for user feedback, if they try to add a SKU that exists everywhere, we should tell them.
                
                Product? existingProduct = null;
                if (model.StoreId.HasValue)
                {
                     existingProduct = await _productService.GetProductBySKUAsync(model.SKU, model.StoreId);
                }
                else
                {
                    // Admin adding to all stores. 
                    // We can check if it exists in *any* store just to warn, or allow partial addition.
                    // For now, let's allow service to handle partial additions. 
                    // But if it exists in ALL stores, service returns empty list.
                }
                
                if (existingProduct != null)
                {
                    ModelState.AddModelError("SKU", "SKU already exists in this store.");
                }
                else
                {
                    var createdProducts = await _productService.CreateProductAsync(model, model.StoreId);
                    
                    if (createdProducts.Count > 0)
                    {
                        TempData["Success"] = $"Product added successfully to {createdProducts.Count} store(s).";
                    }
                    else
                    {
                         // Could correspond to duplicates in all targets
                         if (User.IsInRole("Admin") && !model.StoreId.HasValue)
                             TempData["Warning"] = "Product SKU already exists in all stores. No new products created.";
                         else
                             TempData["Success"] = "Product added (or already existed).";
                    }
                    
                    return RedirectToAction(nameof(Index));
                }
            }

            var categories = await _productService.GetAllCategoriesAsync();
            ViewBag.Categories = new SelectList(categories, "CategoryId", "CategoryName", model.CategoryId);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var storeId = await GetCurrentStoreIdAsync();
            var product = await _productService.GetProductByIdAsync(id);
            
            if (product == null) return NotFound();
            
            // Security check: Manager can only edit their store's product
            if (storeId.HasValue && product.StoreId != storeId.Value) return Forbid();

            var model = new ProductViewModel
            {
                ProductId = product.ProductId,
                ProductName = product.ProductName,
                SKU = product.SKU,
                CategoryId = product.CategoryId,
                StoreId = product.StoreId,
                Price = product.Price,
                Description = product.Description,
                ImageUrl = product.ImageUrl,
                IsActive = product.IsActive,
                ManageStock = product.Inventory != null,
                StockQuantity = product.Inventory?.Quantity ?? 0,
                LowStockAlert = product.Inventory?.LowStockThreshold ?? 5
            };

            var categories = await _productService.GetAllCategoriesAsync();
            ViewBag.Categories = new SelectList(categories, "CategoryId", "CategoryName", model.CategoryId);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProductViewModel model)
        {
            var storeId = await GetCurrentStoreIdAsync();
            
            // Security check pre-load
            var existingProductCheck = await _productService.GetProductByIdAsync(model.ProductId);
             if (existingProductCheck == null) return NotFound();
            if (storeId.HasValue && existingProductCheck.StoreId != storeId.Value) return Forbid();
            
            if (ModelState.IsValid)
            {
                // Check if user has permission to edit this product
                var storeIdClaim = User.FindFirst("StoreId");
                int? userStoreId = storeIdClaim != null ? int.Parse(storeIdClaim.Value) : null;
                
                var currentProduct = await _productService.GetProductByIdAsync(model.ProductId);
                if (currentProduct != null && !User.IsInRole("Admin") && currentProduct.StoreId != userStoreId)
                {
                     return Forbid();
                }

                // Check for SKU conflict: same SKU in SAME store but different product ID
                // currentProduct.StoreId should be used for scope
                var existingProduct = await _productService.GetProductBySKUAsync(model.SKU, currentProduct?.StoreId);

                if (existingProduct != null && existingProduct.ProductId != model.ProductId)
                {
                    ModelState.AddModelError("SKU", "SKU already exists for another product in this store.");
                }
                else
                {
                     // Ensure StoreId is preserved or updated correctly
                     if (!User.IsInRole("Admin"))
                     {
                         model.StoreId = userStoreId;
                     } 
                     // Admin can change StoreId via model if field exists in form, otherwise preserve original? 
                     // UpdateProductAsync updates properties from model. We need to make sure CreateProductAsync accepts storeId but Update maps it?
                     // ProductService.UpdateProductAsync doesn't explicitly map StoreId currently. Let's fix that too or rely on preserved value if not in ViewModel?
                     // ViewModel has StoreId now.
                     
                    var result = await _productService.UpdateProductAsync(model);
                    if (result)
                    {
                        TempData["Success"] = "Product updated successfully";
                        return RedirectToAction(nameof(Index));
                    }
                    ModelState.AddModelError(string.Empty, "Failed to update product.");
                }
            }

            var categories = await _productService.GetAllCategoriesAsync();
            ViewBag.Categories = new SelectList(categories, "CategoryId", "CategoryName", model.CategoryId);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var storeId = await GetCurrentStoreIdAsync();
            var product = await _productService.GetProductByIdAsync(id);
            if (product == null) return NotFound();
             if (storeId.HasValue && product.StoreId != storeId.Value) return Forbid();

            var result = await _productService.DeleteProductAsync(id);
            if (result)
            {
                TempData["Success"] = "Product deleted successfully";
            }
            else
            {
                TempData["Error"] = "Failed to delete product. It may be part of an existing bill or transaction.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
             var storeId = await GetCurrentStoreIdAsync();
            var product = await _productService.GetProductByIdAsync(id);
            if (product == null) return NotFound();
             if (storeId.HasValue && product.StoreId != storeId.Value) return Forbid();

            var result = await _productService.ToggleStatusAsync(id);
            if (result)
            {
                TempData["Success"] = "Product status updated";
            }
            else
            {
                TempData["Error"] = "Failed to update product status";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> GenerateSKU(int categoryId)
        {
            var category = await _productService.GetCategoryByIdAsync(categoryId);
            if (category == null)
            {
                return Json(new { sku = "" });
            }

            var sku = await _productService.GenerateSKUAsync(category.CategoryName);
            return Json(new { sku });
        }
    }
}
