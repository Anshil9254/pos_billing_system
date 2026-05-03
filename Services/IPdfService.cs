using pos_billing_system.Models;
using pos_billing_system.Models.ViewModels;

namespace pos_billing_system.Services
{
    public interface IPdfService
    {
        byte[] GenerateInvoice(Bill bill);
        byte[] GenerateSalesReportPdf(SalesReportViewModel report, string title, string subtitle);
        byte[] GenerateStockReportPdf(StockReportViewModel report, string title);
        byte[] GenerateDashboardReportPdf(DashboardViewModel dashboard);
    }
}
