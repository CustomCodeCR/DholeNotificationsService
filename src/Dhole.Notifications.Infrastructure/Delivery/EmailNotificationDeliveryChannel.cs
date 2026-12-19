using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;
using System.Text.Json;
using Dhole.Notifications.Application.Abstractions;
using Dhole.Notifications.Domain.Notifications.Entities;
using Dhole.Notifications.Domain.Notifications.Enums;
using Microsoft.Extensions.Options;

namespace Dhole.Notifications.Infrastructure.Delivery;

public sealed class EmailNotificationDeliveryChannel(IOptions<EmailOptions> options) : INotificationDeliveryChannel
{
    private const int MaxCcRecipients = 25;
    private const int MaxAttachmentCount = 30;
    private const int MaxAttachmentBytes = 20 * 1024 * 1024;

    private readonly EmailOptions _options = options.Value;
    public NotificationChannel Channel => NotificationChannel.Email;

    public async Task<NotificationDeliveryResult> SendAsync(NotificationMessage message, NotificationRecipient recipient, CancellationToken cancellationToken = default)
    {
        if (message.NotificationType is "pricing.rate.accepted.idtra-pending"
            or "pricing.rate.accepted.opening" or "pricing.rate.accepted.notice")
            return NotificationDeliveryResult.Failure("SMTP", "obsolete_opening_notification",
                "Replaced by confirmed operational opening notifications.", retryable: false);
        if (!_options.IsEnabledFor(message.NotificationType, message.EntityType))
            return NotificationDeliveryResult.Failure("SMTP", "email_not_configured", "Email delivery is disabled.", retryable: false);
        if (string.IsNullOrWhiteSpace(_options.Host) || string.IsNullOrWhiteSpace(_options.FromAddress))
            return NotificationDeliveryResult.Failure("SMTP", "email_configuration_invalid", "SMTP host and FromAddress are required.", retryable: false);
        if (string.IsNullOrWhiteSpace(recipient.Address) || !recipient.Address.Contains('@'))
            return NotificationDeliveryResult.Failure("SMTP", "invalid_recipient", "Recipient email address is invalid.", retryable: false);

        using var mail = new MailMessage();
        mail.From = new MailAddress(_options.FromAddress, _options.FromName);
        mail.To.Add(new MailAddress(recipient.Address, recipient.DisplayName));
        mail.Subject = message.Subject ?? string.Empty;
        mail.Body = message.Body ?? string.Empty;
        mail.IsBodyHtml = true;
        AttachInlineCorporateLogo(mail);

        try
        {
            AddAttachments(mail, message.PayloadJson, message.NotificationType);
        }
        catch (Exception ex) when (ex is JsonException or FormatException or InvalidDataException)
        {
            return NotificationDeliveryResult.Failure(
                "SMTP",
                "email_attachment_invalid",
                ex.Message,
                retryable: false);
        }

        using var smtp = new SmtpClient(_options.Host, _options.Port)
        {
            EnableSsl = _options.EnableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = string.IsNullOrWhiteSpace(_options.UserName),
        };
        if (!string.IsNullOrWhiteSpace(_options.UserName))
            smtp.Credentials = new NetworkCredential(_options.UserName, _options.Password);

        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            await smtp.SendMailAsync(mail);
        }
        catch (SmtpException ex)
        {
            // SMTP can fail after accepting DATA, so the delivery outcome is
            // ambiguous. Automatically retrying may produce duplicate emails.
            // Keep the message for manual reconciliation instead.
            return NotificationDeliveryResult.Failure(
                "SMTP", "smtp_delivery_unconfirmed", ex.Message, retryable: false);
        }
        // Cancellation after SMTP acceptance must not turn a successful send
        // into an error that the worker tries again.
        return NotificationDeliveryResult.Success("SMTP");
    }

    private const string CorporateLogoCid = "dhole-castro-fallas-logo";
    private const string CorporateLogoResource = "Dhole.Notifications.Infrastructure.Delivery.Assets.CastroFallasLogoWhite.png";

    internal static void AttachInlineCorporateLogo(MailMessage mail)
    {
        if (mail.Body?.Contains("cid:" + CorporateLogoCid, StringComparison.OrdinalIgnoreCase) != true)
            return;

        var resource = typeof(EmailNotificationDeliveryChannel).Assembly
            .GetManifestResourceStream(CorporateLogoResource)
            ?? throw new InvalidOperationException("The embedded Castro Fallas email logo is missing.");

        var view = AlternateView.CreateAlternateViewFromString(mail.Body, Encoding.UTF8, MediaTypeNames.Text.Html);
        try
        {
            var logo = new LinkedResource(resource, "image/png");
            logo.ContentId = CorporateLogoCid;
            logo.TransferEncoding = TransferEncoding.Base64;
            view.LinkedResources.Add(logo);
            mail.AlternateViews.Add(view);
        }
        catch
        {
            view.Dispose();
            resource.Dispose();
            throw;
        }
    }

    private static void AddAttachments(MailMessage mail, string? payloadJson, string notificationType)
    {
        var requireAssignmentPdf = string.Equals(notificationType, "courier.miami-locker.assigned", StringComparison.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(payloadJson) || payloadJson.Trim() == "{}")
        {
            if (requireAssignmentPdf)
                throw new InvalidDataException("Courier assignment email requires its PDF attachment.");
            return;
        }

        using var document = JsonDocument.Parse(payloadJson);
        var root = document.RootElement;
        AddCcRecipients(mail, root, notificationType);

        if (TryGet(root, "attachments", out var attachments) && attachments.ValueKind == JsonValueKind.Array)
        {
            var count = 0;
            foreach (var attachment in attachments.EnumerateArray())
            {
                count++;
                if (count > MaxAttachmentCount)
                    throw new InvalidDataException($"Email cannot contain more than {MaxAttachmentCount} attachments.");

                AddAttachment(mail, attachment, requireAssignmentPdf);
            }

        }
        else if (TryGet(root, "attachment", out var singleAttachment) && singleAttachment.ValueKind == JsonValueKind.Object)
            AddAttachment(mail, singleAttachment, requireAssignmentPdf);

        if (requireAssignmentPdf && mail.Attachments.Count != 1)
            throw new InvalidDataException("Courier assignment email requires exactly one PDF attachment.");
    }

    private static void AddCcRecipients(MailMessage mail, JsonElement payload, string notificationType)
    {
        if (!TryGet(payload, "cc", out var cc) || cc.ValueKind == JsonValueKind.Null)
            return;

        if (cc.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("Email cc payload must be an array of addresses.");
        if (cc.GetArrayLength() > MaxCcRecipients)
            throw new InvalidDataException($"Email cc recipient count exceeds {MaxCcRecipients}.");

        foreach (var item in cc.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(item.GetString()))
                throw new InvalidDataException("Email cc recipient must be a non-empty address.");

            var recipient = new MailAddress(item.GetString()!.Trim());
            // Las notificaciones de tarifas ya en cola también deben respetar la
            // exclusión del vendedor corporativo, incluso tras un reintento.
            if (SuppressCorporatePricingCopy(notificationType, payload, recipient.Address))
                continue;

            if (mail.To.Any(address => address.Address.Equals(recipient.Address, StringComparison.OrdinalIgnoreCase))
                || mail.CC.Any(address => address.Address.Equals(recipient.Address, StringComparison.OrdinalIgnoreCase)))
                continue;

            mail.CC.Add(recipient);
        }
    }

    private static bool SuppressCorporatePricingCopy(
        string notificationType, JsonElement payload, string address)
    {
        if (!string.Equals(notificationType, "pricing.rate.sent-to-seller", StringComparison.OrdinalIgnoreCase)
            || !string.Equals(address, "jmesen@castrofallas.com", StringComparison.OrdinalIgnoreCase))
            return false;

        var executiveName = GetString(payload, "sellerName");
        if (string.IsNullOrWhiteSpace(executiveName))
            return false;

        var normalizedName = string.Join(" ", executiveName.Split(
            (char[]?)null,
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

        return string.Equals(normalizedName, "Castro Fallas", StringComparison.OrdinalIgnoreCase);
    }

    private static void AddAttachment(MailMessage mail, JsonElement element, bool requireAssignmentPdf)
    {
        if (element.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Email attachment payload must be an object.");

        var fileName = GetString(element, "fileName");
        var contentBase64 = GetString(element, "contentBase64") ?? GetString(element, "base64Content");
        var contentType = GetString(element, "contentType") ?? "application/octet-stream";

        if (string.IsNullOrWhiteSpace(fileName) || string.IsNullOrWhiteSpace(contentBase64))
            throw new InvalidDataException("Email attachment requires fileName and contentBase64.");

        var content = Convert.FromBase64String(contentBase64);
        if (content.Length == 0)
            throw new InvalidDataException("Email attachment cannot be empty.");
        if (content.Length > MaxAttachmentBytes)
            throw new InvalidDataException($"Email attachment exceeds the {MaxAttachmentBytes / 1024 / 1024} MB limit.");

        var safeFileName = Path.GetFileName(fileName.Trim());
        if (string.IsNullOrWhiteSpace(safeFileName))
            safeFileName = "attachment";

        if (requireAssignmentPdf &&
            (!safeFileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) ||
             !string.Equals(contentType, MediaTypeNames.Application.Pdf, StringComparison.OrdinalIgnoreCase) ||
             content.Length < 5 || !content.AsSpan(0, 5).SequenceEqual("%PDF-"u8)))
            throw new InvalidDataException("Courier assignment attachment must be a valid PDF.");

        var stream = new MemoryStream(content, writable: false);
        try
        {
            var attachment = new Attachment(stream, safeFileName, contentType);
            if (requireAssignmentPdf)
            {
                attachment.ContentDisposition!.Inline = false;
                attachment.TransferEncoding = TransferEncoding.Base64;
            }
            mail.Attachments.Add(attachment);
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    private static bool TryGet(JsonElement element, string name, out JsonElement value)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (!property.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                    continue;

                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static string? GetString(JsonElement element, string name)
        => TryGet(element, name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()?.Trim()
            : null;
}
