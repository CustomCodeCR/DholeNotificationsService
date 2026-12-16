using Dhole.Notifications.Infrastructure.Delivery;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Dhole.Notifications.IntegrationTests;

[TestClass]
public sealed class OperationsPrealertEmailPolicyTests
{
    [TestMethod]
    public void DisabledEmailCannotBeBypassedByLegacyOperationsPrealertFlag()
    {
        var options = new EmailOptions();
        Assert.IsFalse(options.IsEnabledFor("operations.origin.prealert", "OperationsCase"));
        options.OperationsPrealertEnabled = true;
        Assert.IsFalse(options.IsEnabledFor("operations.origin.prealert", "OperationsCase"));
        Assert.IsFalse(options.IsEnabledFor("operations.origin.prealert", "RateHeader"));
        Assert.IsFalse(options.IsEnabledFor("crm.commitment.escalated.v1", "Followup"));
        Assert.IsFalse(options.IsEnabledFor("operations.transit.assigned", "OperationsCase"));
        options.Enabled = true;
        Assert.IsTrue(options.IsEnabledFor("operations.origin.prealert", "OperationsCase"));
        Assert.IsTrue(options.IsEnabledFor("crm.commitment.escalated.v1", "Followup"));
    }
}
