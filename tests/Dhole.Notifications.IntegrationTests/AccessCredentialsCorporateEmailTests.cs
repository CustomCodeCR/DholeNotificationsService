using Dhole.Notifications.Application.Services;
using Dhole.Notifications.Contracts.Notifications;
using Dhole.Notifications.Infrastructure.Delivery;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Dhole.Notifications.IntegrationTests;

[TestClass]
public sealed class AccessCredentialsCorporateEmailTests
{
    [TestMethod]
    public void CredentialsUseSharedCorporateLayoutAndEncodePassword()
    {
        var sender = new AccessCredentialsEmailSender(Options.Create(new EmailOptions()),
            Options.Create(new AccessCredentialsEmailOptions { AccessUrl = "https://example.com/login" }));
        var body = sender.BuildBody(new SendAccessCredentialsEmailRequest(Guid.NewGuid(), "demo",
            "demo@example.com", "Demo", "test<&>123"));
        StringAssert.Contains(body, CorporateEmailLayout.Marker);
        StringAssert.Contains(body, "cid:dhole-castro-fallas-logo");
        StringAssert.Contains(body, "background:#a80e18");
        StringAssert.Contains(body, "test&lt;&amp;&gt;123");
        StringAssert.Contains(body, "https://example.com/login");
        StringAssert.Contains(body, "Primer ingreso");
        Assert.IsFalse(body.Contains("test<&>123", StringComparison.Ordinal));
    }
}
