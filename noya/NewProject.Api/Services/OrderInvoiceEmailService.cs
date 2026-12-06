
using Microsoft.EntityFrameworkCore;
using NewProject.Api.Data;

namespace NewProject.Api.Services;

public class OrderInvoiceEmailService
{
    private readonly AppDbContext _db;
    private readonly InvoicePdfService _pdfService;
    private readonly GmailEmailSender _emailSender;

    public OrderInvoiceEmailService(
        AppDbContext db,
        InvoicePdfService pdfService,
        GmailEmailSender emailSender)
    {
        _db = db;
        _pdfService = pdfService;
        _emailSender = emailSender;
    }

    public async Task SendOrderInvoiceAsync(
        int orderId,
        CancellationToken ct)
    {
        // 
        var order = await _db.Orders
            .AsNoTracking()
            .Include(x => x.User)
            .Include(x => x.Items)
            .FirstOrDefaultAsync(
                x => x.Id == orderId, ct);

        if (order == null)
        {
            throw new InvalidOperationException(
                "Order not found.");
        }

        // pdf generation
        byte[] pdfBytes =
            _pdfService.GenerateInvoice(order);

        // Save PDF in Windows Documents folder
        string folderPath = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.MyDocuments),
            "NewProjectInvoices");

        // Create folder if it does not exist
        Directory.CreateDirectory(folderPath);

        // Create PDF filename
        string filePath = Path.Combine(
            folderPath,
            $"Invoice-{order.OrderNumber}.pdf");

        // save pdf
        await File.WriteAllBytesAsync(
            filePath,
            pdfBytes,
            ct);

        // Print location in Visual Studio Output
        Console.WriteLine(
            $"INVOICE PDF GENERATED: {filePath}");

        // Send email with PDF attachment
        await _emailSender.SendInvoiceAsync(
            order.User.Email,
            order.User.FullName,
            order.OrderNumber,
            order.TotalAmount,
            pdfBytes,
            ct);

      
    }
}


