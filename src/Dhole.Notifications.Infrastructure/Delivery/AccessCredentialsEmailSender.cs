using System.Net;
using System.Net.Mail;
using Dhole.Notifications.Application.Abstractions;
using Dhole.Notifications.Application.Services;
using Dhole.Notifications.Contracts.Notifications;
using Microsoft.Extensions.Options;

namespace Dhole.Notifications.Infrastructure.Delivery;

public sealed class AccessCredentialsEmailSender(
    IOptions<EmailOptions> emailOptions,
    IOptions<AccessCredentialsEmailOptions> credentialsOptions)
    : IAccessCredentialsEmailSender
{
    private readonly EmailOptions _emailOptions = emailOptions.Value;
    private readonly AccessCredentialsEmailOptions _credentialsOptions = credentialsOptions.Value;

    public async Task SendAsync(
        SendAccessCredentialsEmailRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!_emailOptions.Enabled)
            throw new InvalidOperationException("Email delivery is disabled.");

        if (string.IsNullOrWhiteSpace(_emailOptions.Host) || string.IsNullOrWhiteSpace(_emailOptions.FromAddress))
            throw new InvalidOperationException("SMTP host and FromAddress are required.");

        if (request.UserId == Guid.Empty)
            throw new ArgumentException("UserId is required.", nameof(request));

        if (string.IsNullOrWhiteSpace(request.UserName))
            throw new ArgumentException("UserName is required.", nameof(request));

        if (string.IsNullOrWhiteSpace(request.TemporaryPassword))
            throw new ArgumentException("TemporaryPassword is required.", nameof(request));

        if (string.IsNullOrWhiteSpace(_credentialsOptions.AccessUrl))
            throw new InvalidOperationException("Access credentials URL is not configured.");

        if (string.IsNullOrWhiteSpace(_credentialsOptions.SupportEmail))
            throw new InvalidOperationException("Access credentials support email is not configured.");

        MailAddress recipient;
        try
        {
            recipient = new MailAddress(request.Email, request.DisplayName);
        }
        catch (FormatException)
        {
            throw new ArgumentException("Recipient email address is invalid.", nameof(request));
        }

        using var mail = new MailMessage
        {
            From = new MailAddress(_emailOptions.FromAddress, _emailOptions.FromName),
            Subject = _credentialsOptions.Subject,
            Body = BuildBody(request),
            IsBodyHtml = true,
        };
        mail.To.Add(recipient);
        EmailNotificationDeliveryChannel.AttachInlineCorporateLogo(mail);

        using var smtp = new SmtpClient(_emailOptions.Host, _emailOptions.Port)
        {
            EnableSsl = _emailOptions.EnableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = string.IsNullOrWhiteSpace(_emailOptions.UserName),
        };

        if (!string.IsNullOrWhiteSpace(_emailOptions.UserName))
            smtp.Credentials = new NetworkCredential(_emailOptions.UserName, _emailOptions.Password);

        cancellationToken.ThrowIfCancellationRequested();
        await smtp.SendMailAsync(mail);
        cancellationToken.ThrowIfCancellationRequested();
    }

    public string BuildBody(SendAccessCredentialsEmailRequest request)
    {
        var loginEmail = WebUtility.HtmlEncode(request.Email.Trim());
        var temporaryPassword = WebUtility.HtmlEncode(request.TemporaryPassword);
        var accessUrl = WebUtility.HtmlEncode(_credentialsOptions.AccessUrl.Trim());
        var supportEmail = WebUtility.HtmlEncode(_credentialsOptions.SupportEmail.Trim());

        var content = $"""
<p>Buenos días,</p>

<p>Le comparto sus credenciales de acceso y el enlace para ingresar al sistema:</p>

<p>
<strong>Usuario:</strong> {loginEmail}<br />
<strong>Contraseña temporal:</strong> {temporaryPassword}
</p>
<p><a href="{accessUrl}" style="display:inline-block;background:#e53520;color:#ffffff;border-radius:8px;padding:12px 18px;font-weight:bold;text-decoration:none;">Ingresar al sistema</a></p>
<p>Acceso directo: <a href="{accessUrl}">{accessUrl}</a></p>
<p><strong>Primer ingreso</strong></p>
<ol><li>Ingrese con su correo y contraseña temporal.</li><li>Establezca y confirme su contraseña personal.</li><li>Guarde los cambios e ingrese nuevamente con su nueva contraseña.</li></ol>

<p>Por motivos de seguridad, estas credenciales son <strong>personales e intransferibles</strong>. Le solicitamos no compartir su usuario, contraseña ni acceso al sistema con ninguna otra persona.</p>

<p>En caso de presentar algún inconveniente para ingresar, por favor <strong>comuníquese conmigo para brindarle asistencia</strong> al correo <a href="mailto:{supportEmail}">{supportEmail}</a>.</p>

<p>Saludos cordiales,<br />Departamento de Tecnología · Grupo Castro Fallas</p>
""";
        return CorporateEmailLayout.Apply(new RenderedNotification(_credentialsOptions.Subject, content), "auth.user.access-credentials").Body;
    }
}
