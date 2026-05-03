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
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text(title).SemiBold().FontSize(20).FontColor(Colors.Black);
                                c.Item().Text(subtitle).FontSize(11).FontColor(Colors.Grey.Darken1);
                                c.Item().Text($"Generated: {DateTime.Now:dd MMM yyyy, hh:mm tt}").FontSize(9).FontColor(Colors.Grey.Medium);
                            });
                            row.ConstantItem(120).AlignRight().AlignMiddle().Text("SmartPOS").Bold().FontSize(14).FontColor(Colors.Grey.Darken1);
                        });
                        col.Item().PaddingTop(6).LineHorizontal(2).LineColor(Colors.Black);
                    });

                    page.Content().PaddingVertical(0.5f, Unit.Centimetre).Column(col =>
                    {
                        // Summary row
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Border(1).BorderColor(Colors.Black).Padding(8).Column(c =>
                            {
                                c.Item().Text("Total Sales").FontSize(8).FontColor(Colors.Grey.Darken1);
                                c.Item().Text($"Rs. {report.TotalSales:N2}").Bold().FontSize(14);
                            });
                            row.ConstantItem(6);
                            row.RelativeItem().Border(1).BorderColor(Colors.Black).Padding(8).Column(c =>
                            {
                                c.Item().Text("Transactions").FontSize(8).FontColor(Colors.Grey.Darken1);
                                c.Item().Text($"{report.TotalTransactions}").Bold().FontSize(14);
                            });
                            row.ConstantItem(6);
                            row.RelativeItem().Border(1).BorderColor(Colors.Black).Padding(8).Column(c =>
                            {
                                c.Item().Text("Avg. Order Value").FontSize(8).FontColor(Colors.Grey.Darken1);
                                c.Item().Text($"Rs. {report.AverageOrderValue:N2}").Bold().FontSize(14);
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
                                    c.Background(Colors.Black).Padding(5).DefaultTextStyle(x => x.FontColor(Colors.White).SemiBold().FontSize(8));

                                header.Cell().Element(HeaderCell).Text("Bill #");
                                header.Cell().Element(HeaderCell).Text("Date / Time");
                                header.Cell().Element(HeaderCell).Text("Cashier");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Qty");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Subtotal");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Tax");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Total");
                                header.Cell().Element(HeaderCell).Text("Payment");
                            });

                            int rowNum = 0;
                            foreach (var item in report.Items)
                            {
                                rowNum++;
                                var bg = rowNum % 2 == 0 ? Colors.Grey.Lighten4 : Colors.White;
                                IContainer DataCell(IContainer c) => c.Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4);

                                table.Cell().Element(DataCell).Text(item.BillNumber).FontSize(8);
                                table.Cell().Element(DataCell).Text($"{item.Date:dd MMM, hh:mm tt}").FontSize(8);
                                table.Cell().Element(DataCell).Text(item.Cashier).FontSize(8);
                                table.Cell().Element(DataCell).AlignRight().Text($"{item.ItemCount}").FontSize(8);
                                table.Cell().Element(DataCell).AlignRight().Text($"Rs.{item.Subtotal:N2}").FontSize(8);
                                table.Cell().Element(DataCell).AlignRight().Text($"Rs.{item.Tax:N2}").FontSize(8);
                                table.Cell().Element(DataCell).AlignRight().Text($"Rs.{item.Total:N2}").Bold().FontSize(8);
                                table.Cell().Element(DataCell).Text(item.PaymentMethod).FontSize(8);
                            }

                            // Totals row
                            IContainer TotalCell(IContainer c) => c.Background(Colors.Grey.Lighten3).Padding(5).DefaultTextStyle(x => x.SemiBold().FontSize(8));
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
                                pmTable.ColumnsDefinition(cols => { cols.RelativeColumn(2); cols.RelativeColumn(); });
                                static IContainer PHdr(IContainer c) => c.Background(Colors.Grey.Lighten2).Padding(5).DefaultTextStyle(x => x.SemiBold().FontSize(9));
                                pmTable.Header(h => { h.Cell().Element(PHdr).Text("Method"); h.Cell().Element(PHdr).AlignRight().Text("Amount"); });
                                foreach (var pm in report.SalesByPaymentMethod)
                                {
                                    static IContainer PCell(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5);
                                    pmTable.Cell().Element(PCell).Text(pm.Key).FontSize(9);
                                    pmTable.Cell().Element(PCell).AlignRight().Text($"Rs.{pm.Value:N2}").FontSize(9);
                                }
                            });
                        }

                        // Category breakdown
                        if (report.SalesByCategory.Any())
                        {
                            col.Item().PaddingTop(12).Text("Sales by Category").SemiBold().FontSize(11);
                            col.Item().PaddingTop(4).Table(catTable =>
                            {
                                catTable.ColumnsDefinition(cols => { cols.RelativeColumn(2); cols.RelativeColumn(); });
                                static IContainer CHdr(IContainer c) => c.Background(Colors.Grey.Lighten2).Padding(5).DefaultTextStyle(x => x.SemiBold().FontSize(9));
                                catTable.Header(h => { h.Cell().Element(CHdr).Text("Category"); h.Cell().Element(CHdr).AlignRight().Text("Amount"); });
                                foreach (var cat in report.SalesByCategory.OrderByDescending(c => c.Value))
                                {
                                    static IContainer CCell(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5);
                                    catTable.Cell().Element(CCell).Text(cat.Key).FontSize(9);
                                    catTable.Cell().Element(CCell).AlignRight().Text($"Rs.{cat.Value:N2}").FontSize(9);
                                }
                            });
                        }
                    });

                    page.Footer().Row(row =>
                    {
                        row.RelativeItem().Text("SmartPOS — Confidential").FontSize(8).FontColor(Colors.Grey.Medium);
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

                    // Header
                    page.Header().Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text(title).SemiBold().FontSize(20).FontColor(Colors.Black);
                                c.Item().Text($"Generated: {DateTime.Now:dd MMM yyyy, hh:mm tt}").FontSize(9).FontColor(Colors.Grey.Darken1);
                            });
                            row.ConstantItem(120).AlignRight().AlignMiddle().Text("SmartPOS").Bold().FontSize(14).FontColor(Colors.Grey.Darken1);
                        });
                        col.Item().PaddingTop(6).LineHorizontal(2).LineColor(Colors.Black);
                    });

                    page.Content().PaddingVertical(0.5f, Unit.Centimetre).Column(col =>
                    {
                        // Summary boxes
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Border(1).BorderColor(Colors.Black).Padding(8).Column(c =>
                            {
                                c.Item().Text("Total Products").FontSize(8).FontColor(Colors.Grey.Darken1);
                                c.Item().Text($"{report.TotalProducts}").Bold().FontSize(14);
                            });
                            row.ConstantItem(6);
                            row.RelativeItem().Border(1).BorderColor(Colors.Black).Padding(8).Column(c =>
                            {
                                c.Item().Text("Total Stock").FontSize(8).FontColor(Colors.Grey.Darken1);
                                c.Item().Text($"{report.TotalStock} units").Bold().FontSize(14);
                            });
                            row.ConstantItem(6);
                            row.RelativeItem().Border(1).BorderColor(Colors.Black).Padding(8).Column(c =>
                            {
                                c.Item().Text("Stock Value").FontSize(8).FontColor(Colors.Grey.Darken1);
                                c.Item().Text($"Rs. {report.TotalStockValue:N2}").Bold().FontSize(14);
                            });
                            row.ConstantItem(6);
                            row.RelativeItem().Border(1).BorderColor(Colors.Black).Padding(8).Column(c =>
                            {
                                c.Item().Text("Low / Out of Stock").FontSize(8).FontColor(Colors.Grey.Darken1);
                                c.Item().Text($"{report.LowStockCount} / {report.OutOfStockCount}").Bold().FontSize(14);
                            });
                        });

                        col.Item().PaddingTop(12);

                        // Product table
                        col.Item().Text("Product Details").SemiBold().FontSize(12);
                        col.Item().PaddingTop(4).Table(table =>
                        {
                            table.ColumnsDefinition(cols =>
                            {
                                cols.ConstantColumn(20);   // #
                                cols.RelativeColumn(3);    // Product
                                cols.RelativeColumn(1.5f); // SKU
                                cols.RelativeColumn(2);    // Category
                                cols.ConstantColumn(40);   // Qty
                                cols.ConstantColumn(40);   // Min
                                cols.ConstantColumn(65);   // Price
                                cols.ConstantColumn(75);   // Stock Value
                                cols.RelativeColumn(1.5f); // Status
                            });

                            // Header row
                            table.Header(header =>
                            {
                                static IContainer HeaderCell(IContainer c) =>
                                    c.Background(Colors.Black).Padding(5).DefaultTextStyle(x => x.FontColor(Colors.White).SemiBold().FontSize(8));

                                header.Cell().Element(HeaderCell).Text("#");
                                header.Cell().Element(HeaderCell).Text("Product");
                                header.Cell().Element(HeaderCell).Text("SKU");
                                header.Cell().Element(HeaderCell).Text("Category");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Qty");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Min");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Price");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Stock Value");
                                header.Cell().Element(HeaderCell).Text("Status");
                            });

                            int rowNum = 0;
                            foreach (var item in report.Items)
                            {
                                rowNum++;
                                var bg = rowNum % 2 == 0 ? Colors.Grey.Lighten4 : Colors.White;
                                IContainer DataCell(IContainer c) => c.Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4);

                                table.Cell().Element(DataCell).Text($"{rowNum}").FontSize(8).FontColor(Colors.Grey.Darken1);
                                table.Cell().Element(DataCell).Text(item.ProductName).FontSize(8);
                                table.Cell().Element(DataCell).Text(item.SKU).FontSize(8).FontColor(Colors.Grey.Darken1);
                                table.Cell().Element(DataCell).Text(item.Category).FontSize(8);
                                table.Cell().Element(DataCell).AlignRight().Text($"{item.Quantity}").Bold().FontSize(8);
                                table.Cell().Element(DataCell).AlignRight().Text($"{item.LowStockThreshold}").FontSize(8);
                                table.Cell().Element(DataCell).AlignRight().Text($"Rs.{item.Price:N2}").FontSize(8);
                                table.Cell().Element(DataCell).AlignRight().Text($"Rs.{item.StockValue:N2}").FontSize(8);
                                table.Cell().Element(DataCell).Text(item.Status).FontSize(8)
                                    .FontColor(item.Status == "Out of Stock" ? Colors.Red.Darken2 :
                                               item.Status == "Low Stock" ? Colors.Orange.Darken2 : Colors.Green.Darken2);
                            }

                            // Total row
                            IContainer TotalCell(IContainer c) => c.Background(Colors.Grey.Lighten3).Padding(5).DefaultTextStyle(x => x.SemiBold().FontSize(8));
                            table.Cell().ColumnSpan(4).Element(TotalCell).Text("TOTAL");
                            table.Cell().Element(TotalCell).AlignRight().Text($"{report.Items.Sum(i => i.Quantity)}");
                            table.Cell().Element(TotalCell).Text("");
                            table.Cell().Element(TotalCell).Text("");
                            table.Cell().Element(TotalCell).AlignRight().Text($"Rs.{report.TotalStockValue:N2}");
                            table.Cell().Element(TotalCell).Text("");
                        });
                    });

                    page.Footer().Row(row =>
                    {
                        row.RelativeItem().Text("SmartPOS — Confidential").FontSize(8).FontColor(Colors.Grey.Medium);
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
        public byte[] GenerateDashboardReportPdf(DashboardViewModel dashboard)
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
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text("Dashboard Report").SemiBold().FontSize(20).FontColor(Colors.Black);
                                c.Item().Text($"Generated: {DateTime.Now:dd MMM yyyy, hh:mm tt}").FontSize(9).FontColor(Colors.Grey.Darken1);
                            });
                            row.ConstantItem(120).AlignRight().AlignMiddle().Text("SmartPOS").Bold().FontSize(14).FontColor(Colors.Grey.Darken1);
                        });
                        col.Item().PaddingTop(6).LineHorizontal(2).LineColor(Colors.Black);
                    });

                    page.Content().PaddingVertical(0.5f, Unit.Centimetre).Column(col =>
                    {
                        // Summary boxes
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Border(1).BorderColor(Colors.Black).Padding(8).Column(c =>
                            {
                                c.Item().Text("Today's Sales").FontSize(8).FontColor(Colors.Grey.Darken1);
                                c.Item().Text($"Rs. {dashboard.TodaySales:N2}").Bold().FontSize(14);
                            });
                            row.ConstantItem(6);
                            row.RelativeItem().Border(1).BorderColor(Colors.Black).Padding(8).Column(c =>
                            {
                                c.Item().Text("Transactions").FontSize(8).FontColor(Colors.Grey.Darken1);
                                c.Item().Text($"{dashboard.TodayTransactions}").Bold().FontSize(14);
                            });
                            row.ConstantItem(6);
                            row.RelativeItem().Border(1).BorderColor(Colors.Black).Padding(8).Column(c =>
                            {
                                c.Item().Text("Total Products").FontSize(8).FontColor(Colors.Grey.Darken1);
                                c.Item().Text($"{dashboard.TotalProducts}").Bold().FontSize(14);
                            });
                            row.ConstantItem(6);
                            row.RelativeItem().Border(1).BorderColor(Colors.Black).Padding(8).Column(c =>
                            {
                                c.Item().Text("Low Stock Items").FontSize(8).FontColor(Colors.Grey.Darken1);
                                c.Item().Text($"{dashboard.LowStockProducts}").Bold().FontSize(14);
                            });
                        });

                        col.Item().PaddingTop(16);

                        // ── Recent Sales ──
                        col.Item().Text("Recent Sales").SemiBold().FontSize(12);
                        col.Item().PaddingTop(4).Table(table =>
                        {
                            table.ColumnsDefinition(cols =>
                            {
                                cols.ConstantColumn(80);  // Bill #
                                cols.RelativeColumn(2);   // Amount
                                cols.RelativeColumn(2);   // Payment Method
                                cols.RelativeColumn(2);   // Time
                                cols.RelativeColumn(1.5f);// Status
                            });

                            table.Header(header =>
                            {
                                static IContainer HeaderCell(IContainer c) =>
                                    c.Background(Colors.Black).Padding(5).DefaultTextStyle(x => x.FontColor(Colors.White).SemiBold().FontSize(8));

                                header.Cell().Element(HeaderCell).Text("Bill #");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Amount");
                                header.Cell().Element(HeaderCell).Text("Payment");
                                header.Cell().Element(HeaderCell).Text("Time");
                                header.Cell().Element(HeaderCell).Text("Status");
                            });

                            if (dashboard.RecentSales.Any())
                            {
                                int rowNum = 0;
                                foreach (var sale in dashboard.RecentSales)
                                {
                                    rowNum++;
                                    var bg = rowNum % 2 == 0 ? Colors.Grey.Lighten4 : Colors.White;
                                    IContainer DataCell(IContainer c) => c.Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4);

                                    table.Cell().Element(DataCell).Text($"#{sale.BillNumber}").FontSize(8);
                                    table.Cell().Element(DataCell).AlignRight().Text($"Rs.{sale.Total:N2}").Bold().FontSize(8);
                                    table.Cell().Element(DataCell).Text(sale.PaymentMethod).FontSize(8);
                                    table.Cell().Element(DataCell).Text($"{sale.CreatedAt:hh:mm tt}").FontSize(8);
                                    table.Cell().Element(DataCell).Text("Completed").FontSize(8).FontColor(Colors.Green.Darken2);
                                }
                            }
                            else
                            {
                                IContainer EmptyCell(IContainer c) => c.Padding(10);
                                table.Cell().ColumnSpan(5).Element(EmptyCell).AlignCenter().Text("No sales today").FontSize(9).FontColor(Colors.Grey.Medium);
                            }
                        });

                        col.Item().PaddingTop(16);

                        // ── Low Stock Alerts ──
                        col.Item().Text("Low Stock Alerts").SemiBold().FontSize(12);
                        col.Item().PaddingTop(4).Table(table =>
                        {
                            table.ColumnsDefinition(cols =>
                            {
                                cols.ConstantColumn(20);   // #
                                cols.RelativeColumn(3);    // Product Name
                                cols.RelativeColumn(2);    // SKU
                                cols.ConstantColumn(60);   // Current Stock
                                cols.ConstantColumn(60);   // Threshold
                            });

                            table.Header(header =>
                            {
                                static IContainer HeaderCell(IContainer c) =>
                                    c.Background(Colors.Black).Padding(5).DefaultTextStyle(x => x.FontColor(Colors.White).SemiBold().FontSize(8));

                                header.Cell().Element(HeaderCell).Text("#");
                                header.Cell().Element(HeaderCell).Text("Product");
                                header.Cell().Element(HeaderCell).Text("SKU");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Stock");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Threshold");
                            });

                            if (dashboard.LowStockAlerts.Any())
                            {
                                int rowNum = 0;
                                foreach (var item in dashboard.LowStockAlerts)
                                {
                                    rowNum++;
                                    var bg = rowNum % 2 == 0 ? Colors.Grey.Lighten4 : Colors.White;
                                    IContainer DataCell(IContainer c) => c.Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4);

                                    table.Cell().Element(DataCell).Text($"{rowNum}").FontSize(8).FontColor(Colors.Grey.Darken1);
                                    table.Cell().Element(DataCell).Text(item.ProductName).FontSize(8);
                                    table.Cell().Element(DataCell).Text(item.SKU).FontSize(8).FontColor(Colors.Grey.Darken1);
                                    table.Cell().Element(DataCell).AlignRight().Text($"{item.CurrentStock}").Bold().FontSize(8)
                                        .FontColor(item.CurrentStock == 0 ? Colors.Red.Darken2 : Colors.Orange.Darken2);
                                    table.Cell().Element(DataCell).AlignRight().Text($"{item.LowStockThreshold}").FontSize(8);
                                }
                            }
                            else
                            {
                                IContainer EmptyCell(IContainer c) => c.Padding(10);
                                table.Cell().ColumnSpan(5).Element(EmptyCell).AlignCenter().Text("All products are in stock").FontSize(9).FontColor(Colors.Green.Darken2);
                            }
                        });
                    });

                    page.Footer().Row(row =>
                    {
                        row.RelativeItem().Text("SmartPOS — Confidential").FontSize(8).FontColor(Colors.Grey.Medium);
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
