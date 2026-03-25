using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using pos_billing_system.Data;
using pos_billing_system.Models.ViewModels;
using pos_billing_system.Models;

namespace pos_billing_system.Services
{
    public class CartService(
        IHttpContextAccessor httpContextAccessor,
        PosDbContext context,
        IConfiguration configuration) : ICartService
    {
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
        private readonly PosDbContext _context = context;
        private readonly IConfiguration _configuration = configuration;
        private const string CartSessionKey = "ShoppingCart";

        private ISession Session => _httpContextAccessor.HttpContext!.Session;

        public CartViewModel GetCart()
        {
            var cart = GetCartFromSession();
            
            // Recalculate discount to ensure validity
            CalculateDiscount(cart);
            cart.TaxRate = GetTaxRate();
            return cart;
        }

        public void AddToCart(int productId, int quantity = 1)
        {
            var product = _context.Products
                .Include(p => p.Inventory)
                .FirstOrDefault(p => p.ProductId == productId);
            if (product == null) return;

            int availableStock = product.Inventory?.Quantity ?? int.MaxValue;

            var cart = GetCartFromSession();
            var existingItem = cart.Items.FirstOrDefault(i => i.ProductId == productId);

            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
                existingItem.StockQuantity = availableStock; // refresh stock cap
            }
            else
            {
                cart.Items.Add(new CartItem
                {
                    ProductId = product.ProductId,
                    ProductName = product.ProductName,
                    ImageUrl = product.ImageUrl,
                    Price = product.Price,
                    Quantity = quantity,
                    StockQuantity = availableStock
                });
            }

            CalculateDiscount(cart);
            SaveCartToSession(cart);
        }

        public void UpdateQuantity(int productId, int quantity)
        {
            var cart = GetCartFromSession();
            var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);

            if (item != null)
            {
                if (quantity <= 0)
                {
                    cart.Items.Remove(item);
                }
                else
                {
                    item.Quantity = quantity;
                }
                // Recalculate happens on GetCart usually, but saving to session freezes current state
                // We should probably recalculate here too or just let GetCart handle it.
                // But SaveCartToSession saves the 'DiscountAmount' which might be stale if we don't recalculate.
                // Let's recalculate before save.
                CalculateDiscount(cart);
                SaveCartToSession(cart);
            }
        }

        public void RemoveFromCart(int productId)
        {
            var cart = GetCartFromSession();
            var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);

            if (item != null)
            {
                cart.Items.Remove(item);
                SaveCartToSession(cart);
            }
        }

        public void ClearCart()
        {
            Session.Remove(CartSessionKey);
        }

        public decimal GetTaxRate()
        {
            return _configuration.GetValue<decimal>("TaxRate", 0.18m);
        }

        private CartViewModel GetCartFromSession()
        {
            var cartJson = Session.GetString(CartSessionKey);
            if (string.IsNullOrEmpty(cartJson))
            {
                return new CartViewModel { TaxRate = GetTaxRate() };
            }

            var cart = JsonSerializer.Deserialize<CartViewModel>(cartJson) ?? new CartViewModel();
            cart.TaxRate = GetTaxRate();
            return cart;
        }

        private void SaveCartToSession(CartViewModel cart)
        {
            var cartJson = JsonSerializer.Serialize(cart);
            Session.SetString(CartSessionKey, cartJson);
        }


        public bool ApplyPromoCode(string code)
        {
            var promo = _context.PromoCodes.FirstOrDefault(p => p.Code == code && p.IsActive);
            if (promo == null) return false;

            // Add a grace period of 24h to account for local vs UTC time mismatches from the input form
            if (DateTime.UtcNow.AddHours(24) < promo.StartDate || DateTime.UtcNow.AddHours(-24) > promo.EndDate) return false;
            if (promo.UsageLimit.HasValue && promo.UsageCount >= promo.UsageLimit) return false;

            // Validate Store Scope
            if (promo.StoreId.HasValue)
            {
                var userIdStr = _httpContextAccessor.HttpContext?.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(userIdStr) && int.TryParse(userIdStr, out int userId))
                {
                    // Check if current user belongs to the same store
                    var userStore = _context.Users.AsNoTracking().Where(u => u.UserId == userId).Select(u => u.StoreId).FirstOrDefault();
                    if (userStore != promo.StoreId)
                    {
                         // Promo code is for a different store
                         return false;
                    }
                }
            }

            // TODO: Validate MinOrderAmount

            var cart = GetCartFromSession();
            cart.DiscountCode = promo.Code;
            cart.DiscountType = promo.DiscountType;
            cart.DiscountValue = promo.Value;

            CalculateDiscount(cart, promo);
            SaveCartToSession(cart);
            return true;
        }

        public void RemovePromoCode()
        {
            var cart = GetCartFromSession();
            cart.DiscountCode = null;
            cart.DiscountAmount = 0;
            cart.DiscountType = null;
            cart.DiscountValue = 0;
            SaveCartToSession(cart);
        }

        public void ApplyManualDiscount(decimal value, bool isPercentage)
        {
            var cart = GetCartFromSession();
            cart.DiscountCode = "MANUAL";
            cart.DiscountType = isPercentage ? "Percentage" : "Fixed";
            cart.DiscountValue = value;
            
            // Manual discount is always Global for V1
            decimal discount = isPercentage
                ? cart.Subtotal * (value / 100)
                : value;

            cart.DiscountAmount = Math.Min(discount, cart.Subtotal); // Cannot exceed subtotal
            SaveCartToSession(cart);
        }

        private void CalculateDiscount(CartViewModel cart, PromoCode? promo = null)
        {
            if (cart.DiscountCode == "MANUAL")
            {
                 ApplyManualDiscount(cart.DiscountValue, cart.DiscountType == "Percentage");
                 return; 
            }

            if (string.IsNullOrEmpty(cart.DiscountCode))
            {
                cart.DiscountAmount = 0;
                return;
            }

            // If promo not passed, fetch it (re-validation)
            if (promo == null)
            {
                promo = _context.PromoCodes.FirstOrDefault(p => p.Code == cart.DiscountCode);
            }

            if (promo == null || !promo.IsActive)
            {
                cart.DiscountAmount = 0;
                cart.DiscountCode = null; // Invalid
                return;
            }

            decimal discount = 0;

            if (promo.Scope == "Global")
            {
                if (promo.DiscountType == "Percentage")
                {
                    discount = cart.Subtotal * (promo.Value / 100);
                    if (promo.MaxDiscountAmount.HasValue)
                    {
                        discount = Math.Min(discount, promo.MaxDiscountAmount.Value);
                    }
                }
                else
                {
                    discount = promo.Value;
                }
            }
            else if (promo.Scope == "Category")
            {
                var targetItems = cart.Items.Where(i => 
                {
                    var prod = _context.Products.Find(i.ProductId); // Using DB context might be slow here if many items. Optimization: Load product details in CartItem or Batch load.
                    // For now, simple.
                    return prod != null && prod.CategoryId == promo.TargetId;
                }).ToList();

                 foreach(var item in targetItems)
                 {
                     if (promo.DiscountType == "Percentage")
                     {
                         discount += item.Total * (promo.Value / 100);
                     }
                     else
                     {
                         // Fixed amount per item? Or per group? Usually per item occurrence or just once?
                         // Assuming Fixed Amount applies to the SUM of eligible items for now, or per Unit?
                         // Let's assume Fixed Amount is total off for the eligible group.
                         // But if user requested "Per Category Wise", usually percentage is preferred. 
                         // Implementation: Percentage widely used. Fixed: apply to total of category.
                     }
                 }
                 if (promo.DiscountType == "Fixed")
                 {
                     if (targetItems.Count > 0) discount = promo.Value;
                 }
            }
            else if (promo.Scope == "Product")
            {
                 var targetItems = cart.Items.Where(i => i.ProductId == promo.TargetId).ToList();
                 foreach(var item in targetItems)
                 {
                      if (promo.DiscountType == "Percentage")
                     {
                         discount += item.Total * (promo.Value / 100);
                     }
                 }
                 if (promo.DiscountType == "Fixed" && targetItems.Count > 0)
                 {
                     discount = promo.Value;
                 }
            }

            cart.DiscountAmount = Math.Min(discount, cart.Subtotal);
        }
    }
}
