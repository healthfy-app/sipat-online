using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Application.Payments;
using SipatOnline.Tenancy.Domain.Payments;
using SipatOnline.Tenancy.Infrastructure.Mail;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// The account at Asaas, seen and set up by its API: the operation only pastes the key. The notices are found again by the
/// address they go to, so the ones of another environment, or of something else the account is used for, are left alone.
/// </summary>
public sealed class AsaasAccountDesk(AsaasClient asaas, IPortalAddresses portals, IOptions<MailServerOptions> mail) : IPaymentAccountDesk
{
    private const string Webhooks = "webhooks";
    private const int ApiVersion = 3;

    /// <summary>What changes an order: paid, given back, disputed, or a charge that can no longer be paid.</summary>
    private static readonly string[] Events =
    [
        "PAYMENT_CONFIRMED", "PAYMENT_RECEIVED", "PAYMENT_REFUNDED", "PAYMENT_REFUND_IN_PROGRESS", "PAYMENT_DELETED", "PAYMENT_DUNNING_RECEIVED",
        "PAYMENT_CHARGEBACK_REQUESTED", "PAYMENT_CHARGEBACK_DISPUTE", "PAYMENT_AWAITING_CHARGEBACK_REVERSAL",
    ];

    /// <summary>The operation answers at its own address in every environment, whether the site has one or not.</summary>
    private string Address => portals.Operation + PaymentNoticeAddress.Asaas;

    public async Task<PaymentStanding> PrepareAsync(PaymentAccount account, bool isNew, CancellationToken cancellationToken)
    {
        var status = await TryAsync(() => asaas.SendAsync<AsaasStatus>(account, HttpMethod.Get, "myAccount/status/", null, cancellationToken));
        var keys = await TryAsync(() => asaas.SendAsync<AsaasPage<AsaasThing>>(account, HttpMethod.Get, "pix/addressKeys?status=ACTIVE&limit=1", null, cancellationToken));
        return new PaymentStanding(Approval(status?.General), keys?.Data is { } active ? active.Count > 0 : null, await ListenAsync(account, isNew, cancellationToken));
    }

    public async Task LeaveAsync(PaymentAccount account, CancellationToken cancellationToken)
    {
        try
        {
            foreach (var webhook in await OursAsync(account, cancellationToken)) await RemoveAsync(account, webhook, cancellationToken);
        }
        catch (PaymentGatewayException)
        {
            // the client logs it; without the account here, a notice that still comes is refused
        }
    }

    /// <summary>Whether the notices come to the site, registered now if they did not. Asaas holds them back after many failures in a row.</summary>
    private async Task<bool> ListenAsync(PaymentAccount account, bool isNew, CancellationToken cancellationToken)
    {
        // Asaas asks for somebody to write to when the notices stop
        var email = mail.Value.To.Split(',')[0].Trim();
        if (email.Length == 0) return false;
        try
        {
            var ours = await OursAsync(account, cancellationToken);
            if (!isNew && ours.Any(webhook => webhook is { Enabled: true, Interrupted: false })) return true;
            foreach (var webhook in ours) await RemoveAsync(account, webhook, cancellationToken);
            var made = await asaas.SendAsync<AsaasWebhook>(account, HttpMethod.Post, Webhooks, new AsaasNewWebhook("SIPAT Online", Address, email, true, false,
                ApiVersion, account.NoticeToken, "SEQUENTIALLY", Events), cancellationToken);
            return made?.Id is not null;
        }
        catch (PaymentGatewayException)
        {
            return false;
        }
    }

    private async Task<IReadOnlyList<AsaasWebhook>> OursAsync(PaymentAccount account, CancellationToken cancellationToken)
    {
        var all = await asaas.SendAsync<AsaasPage<AsaasWebhook>>(account, HttpMethod.Get, $"{Webhooks}?limit=100", null, cancellationToken);
        return [.. (all?.Data ?? []).Where(webhook => webhook.Id is not null && string.Equals(webhook.Url, Address, StringComparison.OrdinalIgnoreCase))];
    }

    private Task RemoveAsync(PaymentAccount account, AsaasWebhook webhook, CancellationToken cancellationToken) =>
        asaas.SendAsync<AsaasThing>(account, HttpMethod.Delete, $"{Webhooks}/{webhook.Id}", null, cancellationToken);

    /// <summary>What Asaas says, or null when it does not: the key may not be let to see it, and the charges go on.</summary>
    private static async Task<T?> TryAsync<T>(Func<Task<T?>> step)
        where T : class
    {
        try
        {
            return await step();
        }
        catch (PaymentGatewayException)
        {
            return null;
        }
    }

    private static AccountApproval? Approval(string? general) => general switch
    {
        "APPROVED" => AccountApproval.Approved,
        "AWAITING_APPROVAL" => AccountApproval.Waiting,
        "PENDING" => AccountApproval.Pending,
        "REJECTED" => AccountApproval.Rejected,
        _ => null,
    };
}
