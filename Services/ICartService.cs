using pos_billing_system.Models.ViewModels;

namespace pos_billing_system.Services
{
    public interface ICartService
    {
        CartViewModel GetCart();
        void AddToCart(int productId, int quantity = 1);
        void UpdateQuantity(int productId, int quantity);
        void RemoveFromCart(int productId);
        void ClearCart();
        decimal GetTaxRate();
        
        bool ApplyPromoCode(string code);
        void RemovePromoCode();
        void ApplyManualDiscount(decimal value, bool isPercentage);
    }
}
