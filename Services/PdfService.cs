using pos_billing_system.Models;
using pos_billing_system.Models.ViewModels;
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

        public byte[] GenerateSalesReportPdf(SalesReportViewModel report, string title, string subtitle)
        {
            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(1.5f, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    // Header
                    page.Header().Column(col =>
                    {
                        col.Item().Text(title).SemiBold().FontSize(20).FontColor(Colors.Blue.Darken2);
                        col.Item().Text(subtitle).FontSize(11).FontColor(Colors.Grey.Darken1);
                        col.Item().Text($"Generated: {DateTime.Now:dd MMM yyyy, hh:mm tt}").FontSize(9).FontColor(Colors.Grey.Medium);
                        col.Item().PaddingTop(4).LineHorizontal(1).LineColor(Colors.Blue.Lighten3);
                    });

                    page.Content().PaddingVertical(0.5f, Unit.Centimetre).Column(col =>
                    {
                        // Summary row
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(8).Column(c =>
                            {
                                c.Item().Text("Total Sales").FontSize(9).FontColor(Colors.Grey.Darken1);
                                c.Item().Text($"Rs. {report.TotalSales:N2}").Bold().FontSize(14).FontColor(Colors.Blue.Darken2);
                            });
                            row.ConstantItem(8);
                            row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(8).Column(c =>
                            {
                                c.Item().Text("Transactions").FontSize(9).FontColor(Colors.Grey.Darken1);
                                c.Item().Text($"{report.TotalTransactions}").Bold().FontSize(14).FontColor(Colors.Green.Darken2);
                            });
                            row.ConstantItem(8);
                            row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(8).Column(c =>
                            {
                                c.Item().Text("Avg. Order Value").FontSize(9).FontColor(Colors.Grey.Darken1);
                                c.Item().Text($"Rs. {report.AverageOrderValue:N2}").Bold().FontSize(14).FontColor(Colors.Teal.Darken1);
                            });
                        });

                        col.Item().PaddingTop(12);

                        // Transactions table
                        col.Item().Text("Transaction Details").SemiBold().FontSize(12);
                        col.Item().PaddingTop(4).Table(table =>
                        {
                            table.ColumnsDefinition(cols =>
                            {
                                cols.ConstantColumn(70);  // Bill #
                                cols.RelativeColumn(2);   // Date
                                cols.RelativeColumn(2);   // Cashier
                                cols.ConstantColumn(35);  // Items
                                cols.ConstantColumn(70);  // Subtotal
                                cols.ConstantColumn(55);  // Tax
                                cols.ConstantColumn(70);  // Total
                                cols.RelativeColumn(1.5f);// Payment
                            });

                            // Header
                            table.Header(header =>
                            {
                                static IContainer HeaderCell(IContainer c) =>
                                    c.Background(Colors.Blue.Darken2).Padding(5).DefaultTextStyle(x => x.FontColor(Colors.White).SemiBold().FontSize(9));

                                header.Cell().Element(HeaderCell).Text("Bill #");
                                header.Cell().Element(HeaderCell).Text("Date / Time");
                                header.Cell().Element(HeaderCell).Text("Cashier");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Qty");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Subtotal");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Tax");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Total");
                                header.Cell().Element(HeaderCell).Text("Payment");
                            });

                            bool alt = false;
                            foreach (var item in report.Items)
                            {
                                alt = !alt;
                                var bg = alt ? Colors.Grey.Lighten5 : Colors.White;
                                IContainer DataCell(IContainer c) => c.Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5);

                                table.Cell().Element(DataCell).Text(item.BillNumber).FontSize(9);
                                table.Cell().Element(DataCell).Text($"{item.Date:dd MMM, hh:mm tt}").FontSize(9);
                                table.Cell().Element(DataCell).Text(item.Cashier).FontSize(9);
                                table.Cell().Element(DataCell).AlignRight().Text($"{item.ItemCount}").FontSize(9);
                                table.Cell().Element(DataCell).AlignRight().Text($"Rs.{item.Subtotal:N2}").FontSize(9);
                                table.Cell().Element(DataCell).AlignRight().Text($"Rs.{item.Tax:N2}").FontSize(9);
                                table.Cell().Element(DataCell).AlignRight().Text($"Rs.{item.Total:N2}").Bold().FontSize(9);
                                table.Cell().Element(DataCell).Text(item.PaymentMethod).FontSize(9);
                            }

                            // Totals row
                            IContainer TotalCell(IContainer c) => c.Background(Colors.Blue.Lighten4).Padding(5).DefaultTextStyle(x => x.SemiBold().FontSize(9));
                            table.Cell().ColumnSpan(4).Element(TotalCell).Text("TOTAL");
                            table.Cell().Element(TotalCell).AlignRight().Text($"Rs.{report.Items.Sum(i => i.Subtotal):N2}");
                            table.Cell().Element(TotalCell).AlignRight().Text($"Rs.{report.Items.Sum(i => i.Tax):N2}");
                            table.Cell().Element(TotalCell).AlignRight().Text($"Rs.{report.TotalSales:N2}");
                            table.Cell().Element(TotalCell).Text("");
                        });

                        // Payment breakdown
                        if (report.SalesByPaymentMethod.Any())
                        {
                            col.Item().PaddingTop(12).Text("Sales by Payment Method").SemiBold().FontSize(11);
                            col.Item().PaddingTop(4).Table(pmTable =>
                            {
                                pmTable.ColumnsDefinition(cols => { cols.RelativeColumn(2); cols.RelativeColumn(); cols.RelativeColumn(); });
                                static IContainer PHdr(IContainer c) => c.Background(Colors.Grey.Lighten2).Padding(5).DefaultTextStyle(x => x.SemiBold().FontSize(9));
                                pmTable.Header(h => { h.Cell().Element(PHdr).Text("Method"); h.Cell().Element(PHdr).AlignRight().Text("Amount"); h.Cell().Element(PHdr).AlignRight().Text("% Share"); });
                                foreach (var pm in report.SalesByPaymentMethod)
                                {
                                    var pct = report.TotalSales > 0 ? (pm.Value / report.TotalSales * 100) : 0;
                                    static IContainer PCell(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5);
                                    pmTable.Cell().Element(PCell).Text(pm.Key).FontSize(9);
                                    pmTable.Cell().Element(PCell).AlignRight().Text($"Rs.{pm.Value:N2}").FontSize(9);
                                    pmTable.Cell().Element(PCell).AlignRight().Text($"{pct:N1}%").FontSize(9);
                                }
                            });
                        }

                        // Category breakdown
                        if (report.SalesByCategory.Any())
                        {
                            col.Item().PaddingTop(12).Text("Sales by Category").SemiBold().FontSize(11);
                            col.Item().PaddingTop(4).Table(catTable =>
                            {
                                catTable.ColumnsDefinition(cols => { cols.RelativeColumn(2); cols.RelativeColumn(); cols.RelativeColumn(); });
                                static IContainer CHdr(IContainer c) => c.Background(Colors.Grey.Lighten2).Padding(5).DefaultTextStyle(x => x.SemiBold().FontSize(9));
                                catTable.Header(h => { h.Cell().Element(CHdr).Text("Category"); h.Cell().Element(CHdr).AlignRight().Text("Amount"); h.Cell().Element(CHdr).AlignRight().Text("% Share"); });
                                foreach (var cat in report.SalesByCategory.OrderByDescending(c => c.Value))
                                {
                                    var pct = report.TotalSales > 0 ? (cat.Value / report.TotalSales * 100) : 0;
                                    static IContainer CCell(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5);
                                    catTable.Cell().Element(CCell).Text(cat.Key).FontSize(9);
                                    catTable.Cell().Element(CCell).AlignRight().Text($"Rs.{cat.Value:N2}").FontSize(9);
                                    catTable.Cell().Element(CCell).AlignRight().Text($"{pct:N1}%").FontSize(9);
                                }
                            });
                        }
                    });

                    page.Footer().Row(row =>
                    {
                        row.RelativeItem().Text("POS Billing System — Confidential").FontSize(8).FontColor(Colors.Grey.Medium);
                        row.RelativeItem().AlignRight().Text(x =>
                        {
                            x.Span("Page ").FontSize(8).FontColor(Colors.Grey.Medium);
                            x.CurrentPageNumber().FontSize(8).FontColor(Colors.Grey.Medium);
                            x.Span(" of ").FontSize(8).FontColor(Colors.Grey.Medium);
                            x.TotalPages().FontSize(8).FontColor(Colors.Grey.Medium);
                        });
                    });
                });
            }).GeneratePdf();
        }

        public byte[] GenerateStockReportPdf(StockReportViewModel report, string title)
        {
            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(1.5f, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    page.Header().Column(col =>
                    {
                        col.Item().Text(title).SemiBold().FontSize(20).FontColor(Colors.Orange.Darken2);
                        col.Item().Text($"Generated: {DateTime.Now:dd MMM yyyy, hh:mm tt}").FontSize(9).FontColor(Colors.Grey.Medium);
                        col.Item().PaddingTop(4).LineHorizontal(1).LineColor(Colors.Orange.Lighten3);
                    });

                    page.Content().PaddingVertical(0.5f, Unit.Centimetre).Column(col =>
                    {
                        // Summary row
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(8).Column(c =>
                            {
                                c.Item().Text("Low Stock").FontSize(9).FontColor(Colors.Grey.Darken1);
                                c.Item().Text($"{report.LowStockCount}").Bold().FontSize(14).FontColor(Colors.Orange.Darken2);
                            });
                            row.ConstantItem(8);
                            row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(8).Column(c =>
                            {
                                c.Item().Text("Out of Stock").FontSize(9).FontColor(Colors.Grey.Darken1);
                                c.Item().Text($"{report.OutOfStockCount}").Bold().FontSize(14).FontColor(Colors.Red.Darken2);
                            });
                            row.ConstantItem(8);
                            row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(8).Column(c =>
                            {
                                c.Item().Text("Total Items").FontSize(9).FontColor(Colors.Grey.Darken1);
                                c.Item().Text($"{report.TotalProducts}").Bold().FontSize(14);
                            });
                        });

                        col.Item().PaddingTop(12).Text("Product Details").SemiBold().FontSize(12);
                        col.Item().PaddingTop(4).Table(table =>
                        {
                            table.ColumnsDefinition(cols =>
                            {
                                cols.RelativeColumn(3);
                                cols.RelativeColumn(1.5f);
                                cols.RelativeColumn(2);
                                cols.ConstantColumn(45);
                                cols.ConstantColumn(50);
                                cols.ConstantColumn(70);
                                cols.RelativeColumn(1.5f);
                            });

                            table.Header(header =>
                            {
                                static IContainer HeaderCell(IContainer c) =>
                                    c.Background(Colors.Orange.Darken2).Padding(5).DefaultTextStyle(x => x.FontColor(Colors.White).SemiBold().FontSize(9));
                                header.Cell().Element(HeaderCell).Text("Product");
                                header.Cell().Element(HeaderCell).Text("SKU");
                                header.Cell().Element(HeaderCell).Text("Category");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Qty");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Min");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Price");
                                header.Cell().Element(HeaderCell).Text("Status");
                            });

                            bool alt = false;
                            foreach (var item in report.Items)
                            {
                                alt = !alt;
                                var bg = item.Quantity == 0 ? Colors.Red.Lighten4 : Colors.Orange.Lighten4;
                                IContainer DataCell(IContainer c) => c.Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5);

                                table.Cell().Element(DataCell).Text(item.ProductName).FontSize(9);
                                table.Cell().Element(DataCell).Text(item.SKU).FontSize(9);
                                table.Cell().Element(DataCell).Text(item.Category).FontSize(9);
                                table.Cell().Element(DataCell).AlignRight().Text($"{item.Quantity}").Bold().FontSize(9).FontColor(item.Quantity == 0 ? Colors.Red.Darken2 : Colors.Orange.Darken2);
                                table.Cell().Element(DataCell).AlignRight().Text($"{item.LowStockThreshold}").FontSize(9);
                                table.Cell().Element(DataCell).AlignRight().Text($"Rs.{item.Price:N2}").FontSize(9);
                                table.Cell().Element(DataCell).Text(item.Status).FontSize(9).FontColor(item.Status == "Out of Stock" ? Colors.Red.Darken2 : Colors.Orange.Darken2);
                            }
                        });
                    });

                    page.Footer().Row(row =>
                    {
                        row.RelativeItem().Text("POS Billing System — Confidential").FontSize(8).FontColor(Colors.Grey.Medium);
                        row.RelativeItem().AlignRight().Text(x =>
                        {
                            x.Span("Page ").FontSize(8).FontColor(Colors.Grey.Medium);
                            x.CurrentPageNumber().FontSize(8).FontColor(Colors.Grey.Medium);
                            x.Span(" of ").FontSize(8).FontColor(Colors.Grey.Medium);
                            x.TotalPages().FontSize(8).FontColor(Colors.Grey.Medium);
                        });
                    });
                });
            }).GeneratePdf();
        }
    }
}
