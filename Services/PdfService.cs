using pos_billing_system.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace pos_billing_system.Services
{
    public class PdfService : IPdfService
    {
        public PdfService()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public byte[] GenerateInvoice(Bill bill)
        {
            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(12));

                    page.Header()
                        .Text($"Invoice #{bill.BillNumber}")
                        .SemiBold().FontSize(24).FontColor(Colors.Blue.Medium);

                    page.Content()
                        .PaddingVertical(1, Unit.Centimetre)
                        .Column(x =>
                        {
                            x.Item().Text($"Date: {bill.CreatedAt:g}");
                            if (bill.User != null)
                                x.Item().Text($"Served by: {bill.User.FullName}");

                            var methods = bill.Payments.Count != 0 
                                ? string.Join(", ", bill.Payments.Select(p => p.PaymentMethod).Distinct()) 
                                : "Cash";
                            x.Item().Text($"Payment Method: {methods}");
                            
                            x.Item().PaddingTop(10).LineHorizontal(1);

                            x.Item().PaddingTop(10).Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(3); // Product
                                    columns.RelativeColumn();  // Quantity
                                    columns.RelativeColumn();  // Price
                                    columns.RelativeColumn();  // Total
                                });

                                table.Header(header =>
                                {
                                    header.Cell().Element(CellStyle).Text("Product");
                                    header.Cell().Element(CellStyle).Text("Qty");
                                    header.Cell().Element(CellStyle).Text("Price");
                                    header.Cell().Element(CellStyle).Text("Total");
                                    
                                    static IContainer CellStyle(IContainer container)
                                    {
                                        return container.DefaultTextStyle(x => x.SemiBold()).PaddingVertical(5).BorderBottom(1).BorderColor(Colors.Grey.Lighten2);
                                    }
                                });

                                foreach (var item in bill.BillItems)
                                {
                                    table.Cell().Element(CellStyle).Text(item.Product?.ProductName ?? "Unknown");
                                    table.Cell().Element(CellStyle).Text(item.Quantity.ToString());
                                    table.Cell().Element(CellStyle).Text($"{item.Price:C}");
                                    table.Cell().Element(CellStyle).Text($"{item.Total:C}");

                                    static IContainer CellStyle(IContainer container)
                                    {
                                        return container.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(5);
                                    }
                                }
                            });

                            x.Item().PaddingTop(10).AlignRight().Text($"Subtotal: {bill.Subtotal:C}");
                            x.Item().AlignRight().Text($"Tax (GST): {bill.Tax:C}");
                            x.Item().AlignRight().Text($"Discount: {bill.Discount:C}");
                            x.Item().PaddingTop(5).AlignRight().Text($"Total: {bill.Total:C}").Bold().FontSize(16);
                        });

                    page.Footer()
                        .AlignCenter()
                        .Text(x =>
                        {
                            x.Span("Thank you for your business!");
                        });
                });
            })
            .GeneratePdf();
        }
    }
}
