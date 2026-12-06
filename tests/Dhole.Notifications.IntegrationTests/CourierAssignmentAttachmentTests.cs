using System.Net.Mail;
using System.Net.Mime;
using System.Reflection;
using System.Text.Json;
using Dhole.Notifications.Infrastructure.Delivery;

namespace Dhole.Notifications.IntegrationTests;

[TestClass]
public sealed class CourierAssignmentAttachmentTests
{
    private const string CourierType = "courier.miami-locker.assigned";
    private static readonly byte[] Pdf = "%PDF-1.7\n1 0 obj\n<<>>\nendobj\n%%EOF\n"u8.ToArray();

    private static void Populate(MailMessage mail, string payload, string type = CourierType)
    {
        var method = typeof(EmailNotificationDeliveryChannel).GetMethod("AddAttachments", BindingFlags.Static | BindingFlags.NonPublic)!;
        try { method.Invoke(null, [mail, payload, type]); }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerException).Throw(); }
    }

    private static string Payload(string name, string mediaType, byte[] bytes) =>
        JsonSerializer.Serialize(new { attachments = new[] { new { fileName = name, contentType = mediaType, contentBase64 = Convert.ToBase64String(bytes) } } });

    [TestMethod]
    public void CourierAssignmentRequiresPdfBeforeSmtp()
    {
        using var mail = new MailMessage();
        Assert.ThrowsExactly<InvalidDataException>(() => Populate(mail, "{}"));
        Assert.ThrowsExactly<InvalidDataException>(() => Populate(mail, "{\"attachments\":[]}"));
        Assert.ThrowsExactly<InvalidDataException>(() => Populate(mail, Payload("assignment.pdf", "application/pdf", [1, 2, 3])));
        Assert.ThrowsExactly<InvalidDataException>(() => Populate(mail, Payload("assignment.txt", "text/plain", Pdf)));
        Assert.AreEqual(0, mail.Attachments.Count);
        Populate(mail, "{}", "generic");
        Assert.AreEqual(0, mail.Attachments.Count);
    }

    [TestMethod]
    [DataRow("Asignacion-CF-PRUEBA.pdf")]
    [DataRow("Asignacion-CF10848.pdf")]
    public void CourierPdfIsSerializedAsRealMimeAttachment(string fileName)
    {
        using var mail = new MailMessage("sender@example.invalid", "recipient@example.invalid")
        { Subject = "Assignment", Body = "<html><body>Assignment</body></html>", IsBodyHtml = true };
        Populate(mail, Payload(fileName, "application/pdf", Pdf));
        Assert.AreEqual(1, mail.Attachments.Count);
        var attachment = mail.Attachments[0];
        Assert.AreEqual(fileName, attachment.Name);
        Assert.AreEqual("application/pdf", attachment.ContentType.MediaType);
        Assert.IsFalse(attachment.ContentDisposition!.Inline);
        Assert.AreEqual(TransferEncoding.Base64, attachment.TransferEncoding);
        using var content = new MemoryStream();
        attachment.ContentStream.CopyTo(content);
        CollectionAssert.AreEqual(Pdf, content.ToArray());
        attachment.ContentStream.Position = 0;

        var pickup = Directory.CreateTempSubdirectory("courier-mail-");
        try
        {
            using var smtp = new SmtpClient
            {
                DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
                PickupDirectoryLocation = pickup.FullName
            };
            smtp.Send(mail);
            var mime = File.ReadAllText(pickup.GetFiles().Single().FullName);
            StringAssert.Contains(mime, "application/pdf");
            StringAssert.Contains(mime, "Content-Disposition: attachment");
            StringAssert.Contains(mime, fileName);
            StringAssert.Contains(mime, Convert.ToBase64String(Pdf));
        }
        finally { pickup.Delete(true); }
    }
}
