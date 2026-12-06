
using Microsoft.AspNetCore.Hosting;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using NewProject.Api.Models;

namespace NewProject.Api.Services;

public class InvoicePdfService
{
    private readonly IWebHostEnvironment _environment;

    public InvoicePdfService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public byte[] GenerateInvoice(Order order)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        // Find the company logo
        string webRoot = _environment.WebRootPath
            ?? Path.Combine(_environment.ContentRootPath, "wwwroot");

        string logoPath = Path.Combine(
            webRoot,
            "images",
            "whitelogo.png");

        if (!File.Exists(logoPath))
        {
            throw new FileNotFoundException(
                "Invoice logo was not found.",
                logoPath);
        }

        byte[] logoBytes = File.ReadAllBytes(logoPath);

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(0);

                page.DefaultTextStyle(x =>
                    x.FontSize(10)
                     .FontColor("#263238"));

                // HEADER - SPLIT PANEL DESIGN
                page.Header()
                    .Height(125)
                    .Row(row =>
                    {
                        // Left green panel
                        row.ConstantItem(190)
                            .Background("#5B55D9")
                            .Padding(25)
                            .Column(left =>
                            {
                                left.Item()
                                    .Text("NOYA")
                                    .FontSize(22)
                                    .Bold()
                                    .FontColor("#FFFFFF");

                                left.Item()
                                    .PaddingTop(8)
                                    .Text("ORDER MANAGEMENT")
                                    .FontSize(8)
                                    .Bold()
                                    .FontColor("#E8E6FF");
                            });

                        // Right white panel
                        row.RelativeItem()
                            .PaddingHorizontal(30)
                            .PaddingVertical(25)
                            .Column(right =>
                            {
                                right.Item()
                                    .AlignRight()
                                    .Text("INVOICE")
                                    .FontSize(25)
                                    .Bold()
                                    .FontColor("#20252B");

                                right.Item()
                                    .AlignRight()
                                    .PaddingTop(5)
                                    .Text("Order confirmation and payment summary")
                                    .FontSize(9)
                                    .FontColor("#777777");
                            });
                    });

                // MAIN CONTENT
                page.Content()
                    .PaddingHorizontal(40)
                    .PaddingTop(30)
                    .PaddingBottom(20)
                    .Column(column =>
                    {
                        column.Spacing(20);

                        // CUSTOMER AND ORDER DETAILS
                        column.Item()
                            .Background("#F0EFFF")
                            .Padding(18)
                            .Row(row =>
                            {
                                // Customer details
                                row.RelativeItem()
                                    .Column(left =>
                                    {
                                        left.Item()
                                            .Text("BILL TO")
                                            .FontSize(9)
                                            .Bold()
                                            .FontColor("#5B55D9");

                                        left.Item()
                                            .PaddingTop(8)
                                            .Text(order.User.FullName)
                                            .FontSize(12)
                                            .Bold();

                                        left.Item()
                                            .PaddingTop(4)
                                            .Text(order.User.Email)
                                            .FontSize(9)
                                            .FontColor("#68756F");

                                        left.Item()
                                            .PaddingTop(4)
                                            .Text(order.ShippingAddress)
                                            .FontSize(9)
                                            .FontColor("#68756F");
                                    });

                                // Invoice details
                                row.RelativeItem()
                                    .AlignRight()
                                    .Column(right =>
                                    {
                                        right.Item()
                                            .AlignRight()
                                            .Text("INVOICE DETAILS")
                                            .FontSize(9)
                                            .Bold()
                                            .FontColor("#5B55D9");

                                        right.Item()
                                            .PaddingTop(8)
                                            .AlignRight()
                                            .Text($"Invoice: {order.OrderNumber}")
                                            .FontSize(9)
                                            .Bold();

                                        right.Item()
                                            .PaddingTop(4)
                                            .AlignRight()
                                            .Text($"Date: {order.CreatedAtUtc:dd MMM yyyy}")
                                            .FontSize(9);

                                        right.Item()
                                            .PaddingTop(4)
                                            .AlignRight()
                                            .Text($"Status: {order.Status}")
                                            .FontSize(9);

                                        right.Item()
                                            .PaddingTop(4)
                                            .AlignRight()
                                            .Text($"Payment: {order.PaymentMethod}")
                                            .FontSize(9);
                                    });
                            });

                        // PRODUCT TABLE
                        column.Item()
                            .PaddingTop(5)
                            .Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(4);
                                    columns.RelativeColumn(1);
                                    columns.RelativeColumn(2);
                                    columns.RelativeColumn(2);
                                });

                                // Table header
                                table.Header(header =>
                                {
                                    header.Cell()
                                        .Element(HeaderStyle)
                                        .Text("Product");

                                    header.Cell()
                                        .Element(HeaderStyle)
                                        .AlignRight()
                                        .Text("Qty");

                                    header.Cell()
                                        .Element(HeaderStyle)
                                        .AlignRight()
                                        .Text("Unit Price");

                                    header.Cell()
                                        .Element(HeaderStyle)
                                        .AlignRight()
                                        .Text("Subtotal");
                                });

                                // Product rows
                                foreach (var item in order.Items)
                                {
                                    table.Cell()
                                        .Element(CellStyle)
                                        .Text(item.ProductName);

                                    table.Cell()
                                        .Element(CellStyle)
                                        .AlignRight()
                                        .Text(item.Quantity.ToString());

                                    table.Cell()
                                        .Element(CellStyle)
                                        .AlignRight()
                                        .Text($"BDT {item.UnitPrice:N2}");

                                    table.Cell()
                                        .Element(CellStyle)
                                        .AlignRight()
                                        .Text($"BDT {item.Subtotal:N2}")
                                        .Bold();
                                }
                            });

                        // TOTAL SECTION
                        column.Item()
                            .PaddingTop(10)
                            .AlignRight()
                            .Width(260)
                            .Background("#F0EFFF")
                            .Padding(18)
                            .Column(total =>
                            {
                                total.Item()
                                    .Text("GRAND TOTAL")
                                    .FontSize(9)
                                    .Bold()
                                    .FontColor("#68756F");

                                total.Item()
                                    .PaddingTop(6)
                                    .Text($"BDT {order.TotalAmount:N2}")
                                    .FontSize(19)
                                    .Bold()
                                    .FontColor("#5B55D9");
                            });

                        // THANK YOU MESSAGE
                        column.Item()
                            .PaddingTop(15)
                            .AlignCenter()
                            .Text("Thank you for shopping with NOYA!")
                            .FontSize(12)
                            .Bold()
                            .FontColor("#5B55D9");
                    });

                // FOOTER WITH COMPANY LOGO
                page.Footer()
                    .Height(80)
                    .Background("#5B55D9")
                    .PaddingHorizontal(40)
                    .PaddingVertical(15)
                    .Row(row =>
                    {
                        // Company logo
                        row.ConstantItem(180)
                            .Height(45)
                            .AlignMiddle()
                            .Image(logoBytes)
                            .FitArea();

                        // Footer text
                        row.RelativeItem()
                            .AlignRight()
                            .AlignMiddle()
                            .Text("Thank you for your trust.")
                            .FontSize(9)
                            .FontColor("#FFFFFF");
                    });
            });
        }).GeneratePdf();
    }

    private static IContainer HeaderStyle(IContainer container)
    {
        return container
            .Background("#5B55D9")
            .DefaultTextStyle(x =>
                x.FontColor("#FFFFFF").Bold())
            .Padding(10);
    }

    private static IContainer CellStyle(IContainer container)
    {
        return container
            .BorderBottom(1)
            .BorderColor("#E5ECE8")
            .PaddingVertical(13)
            .PaddingHorizontal(8);
    }
}
