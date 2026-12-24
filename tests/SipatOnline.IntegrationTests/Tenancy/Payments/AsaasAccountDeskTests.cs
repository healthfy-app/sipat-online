using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Payments;
using SipatOnline.Tenancy.Infrastructure.Mail;
using SipatOnline.Tenancy.Infrastructure.Orders;

namespace SipatOnline.IntegrationTests.Tenancy.Payments;

/// <summary>What the operation is told of its account at Asaas, and the notices the site registers there by itself.</summary>
public sealed class AsaasAccountDeskTests : IDisposable
{
    private const string Address = "https://ops.sipat.test/api/site/payments/asaas";

    private static readonly PaymentAccount Account = new(AsaasStub.Key, "um-token-de-aviso-com-mais-de-32-caracteres", DateTimeOffset.UnixEpoch, new PaymentWays(true, true, true, 5));

    private readonly AsaasStub asaas = new();
    private readonly HttpClient http;
    private readonly AsaasAccountDesk desk;

    public AsaasAccountDeskTests()
    {
        http = new HttpClient(asaas);
        desk = new AsaasAccountDesk(new AsaasClient(http, Options.Create(new AsaasOptions()), NullLogger<AsaasClient>.Instance), new Portals(),
            Options.Create(new MailServerOptions { To = "vendas@sipat.test, outra@sipat.test" }));
    }

    [Fact]
    public async Task The_notices_are_registered_once_and_again_when_asaas_held_them_back()
    {
        asaas.Webhooks["wh_9"] = new() { ["id"] = "wh_9", ["url"] = "https://outro-sistema.test/asaas", ["enabled"] = true, ["interrupted"] = false };

        Assert.Equal(new PaymentStanding(AccountApproval.Approved, true, true), await desk.PrepareAsync(Account, isNew: true, CancellationToken.None));
        var ours = asaas.Webhooks["wh_2"];
        Assert.Equal((Address, "vendas@sipat.test", Account.NoticeToken), ((string?)ours["url"], (string?)ours["email"], (string?)ours["authToken"]));

        // working as it is, it is left alone; held back, another takes its place; and a new key brings a new secret
        asaas.Calls.Clear();
        await desk.PrepareAsync(Account, isNew: false, CancellationToken.None);
        Assert.DoesNotContain(asaas.Calls, call => call.Call.StartsWith("POST", StringComparison.Ordinal));
        ours["interrupted"] = true;
        Assert.True((await desk.PrepareAsync(Account, isNew: false, CancellationToken.None)).IsNotified);
        Assert.Contains(asaas.Calls, call => call.Call == "POST webhooks");

        await desk.LeaveAsync(Account, CancellationToken.None);
        Assert.Equal(["wh_9"], asaas.Webhooks.Keys);
    }

    [Fact]
    public async Task What_the_key_may_not_see_is_unknown_and_not_bad()
    {
        (asaas.Approval, asaas.HasPixKey) = ("PENDING", false);
        asaas.Forbidden = "webhooks";
        Assert.Equal(new PaymentStanding(AccountApproval.Pending, false, false), await desk.PrepareAsync(Account, isNew: true, CancellationToken.None));

        asaas.Failure = HttpStatusCode.ServiceUnavailable;
        Assert.Equal(new PaymentStanding(null, null, false), await desk.PrepareAsync(Account, isNew: true, CancellationToken.None));
        await desk.LeaveAsync(Account, CancellationToken.None);
    }

    public void Dispose()
    {
        http.Dispose();
        asaas.Dispose();
    }

    private sealed class Portals : IPortalAddresses
    {
        public string Operation => "https://ops.sipat.test";

        public string Of(string key) => $"https://{key}.sipat.test";

        public bool IsOperation(string key) => key == "ops";
    }
}
