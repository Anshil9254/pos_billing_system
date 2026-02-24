using pos_billing_system.Models;

namespace pos_billing_system.Services
{
    public interface IPdfService
    {
        byte[] GenerateInvoice(Bill bill);
    }
}
