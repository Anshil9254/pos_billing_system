using pos_billing_system.Models;

namespace pos_billing_system.Models.ViewModels
{
    public class BnplCustomerViewModel
    {
        public Customer Customer { get; set; }
        public decimal TotalDebt { get; set; }
        public string? StoreName { get; set; }
        public int? StoreId { get; set; }
    }
}
