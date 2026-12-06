
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace NewProject.Api.Services;

public class GmailEmailSender
{
    private readonly IConfiguration _configuration;

    public GmailEmailSender(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task SendCodeAsync(
        string email,
        string code,
        string purpose,
        CancellationToken cancellationToken = default)
    {
        var section = _configuration.GetSection("Email");

        var message = new MimeMessage();

        message.From.Add(new MailboxAddress(
            section["SenderName"] ?? "NOYA",
            section["Username"]!));

        message.To.Add(MailboxAddress.Parse(email));

        message.Subject = purpose == "Registration"
            ? "Verify your email"
            : "Password reset verification";

        message.Body = new TextPart("plain")
        {
            Text = $"""
                Hello,

                Your verification code is: {code}

                This code expires in 10 minutes.
                """
        };

        await SendMessageAsync(message, cancellationToken);
    }

    public async Task SendInvoiceAsync(
        string email,
        string customerName,
        string orderNumber,
        decimal totalAmount,
        byte[] pdfBytes,
        CancellationToken cancellationToken = default)
    {
        var message = new MimeMessage();

        var section = _configuration.GetSection("Email");

        message.From.Add(new MailboxAddress(
            section["SenderName"] ?? "NOYA",
            section["Username"]!));

        message.To.Add(MailboxAddress.Parse(email));

        message.Subject =
            $"NOYA Invoice - {orderNumber}";

        var body = new BodyBuilder();

        body.HtmlBody = $"""
            <html>
            <body style="font-family: Arial;">
                <h2 style="color: #5B55D9;">
                    Thank you for shopping with NOYA!
                </h2>

                <p>Hello {System.Net.WebUtility.HtmlEncode(customerName)},</p>

                <p>Your order has been placed successfully.</p>

                <p>Order Number: {orderNumber}</p>

                <p>Total Amount: ৳{totalAmount:N2}</p>

                <p>Your PDF invoice is attached.</p>

                <p>Thank you!</p>
            </body>
            </html>
            """;

        body.TextBody = $"""
            Hello {customerName},

            Your order has been placed successfully.

            Order Number: {orderNumber}
            Total Amount: BDT {totalAmount:N2}

            Your invoice PDF is attached.

            Thank you for shopping with NOYA!
            """;

        body.Attachments.Add(
            $"Invoice-{orderNumber}.pdf",
            pdfBytes,
            ContentType.Parse("application/pdf"));

        message.Body = body.ToMessageBody();

        await SendMessageAsync(message, cancellationToken);
    }

    private async Task SendMessageAsync(
        MimeMessage message,
        CancellationToken ct)
    {
        var section = _configuration.GetSection("Email");

        string username = section["Username"]
            ?? throw new InvalidOperationException(
                "Email Username is missing.");

        string password = section["AppPassword"]
            ?? throw new InvalidOperationException(
                "Email AppPassword is missing.");

        // Gmail displays app passwords in groups of four characters. Allow
        // either the displayed form or the space-free form in configuration.
        password = string.Concat(password.Where(c => !char.IsWhiteSpace(c)));

        if (password.Length == 0)
        {
            throw new InvalidOperationException(
                "Email AppPassword is empty.");
        }

        string host = section["Host"] ?? "smtp.gmail.com";

        int port = int.Parse(section["Port"] ?? "587");

        using var smtp = new SmtpClient();
        
        await smtp.ConnectAsync(
            host,
            port,
            SecureSocketOptions.StartTls,
            ct);

        await smtp.AuthenticateAsync(
            username,
            password,
            ct);

        await smtp.SendAsync(message, ct);

        await smtp.DisconnectAsync(true, ct);
    }
}
