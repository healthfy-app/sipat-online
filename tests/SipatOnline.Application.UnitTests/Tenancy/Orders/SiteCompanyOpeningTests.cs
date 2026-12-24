using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Tenancy.Application;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>
/// The company opened from a paid order: only one, at an address that is free, with its e-mails asked once.
/// </summary>
public sealed class SiteCompanyOpeningTests : SitePurchaseScene
{
    [Fact]
    public async Task Only_a_paid_order_opens_a_company_and_only_one()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        Refused.With(await Activate(ticket), "order.not_paid", ErrorKind.Conflict);
        Refused.With(await Activate("outro"), "order.not_found", ErrorKind.NotFound);
        Assert.Empty(tenants.Tenants);

        gateway.Set("pay_1", PaymentState.Paid);
        await Settle("pay_1");
        journal.Clear();
        var opened = await Activate(ticket);

        var tenant = Assert.Single(tenants.Tenants);
        Assert.Equal((SiteOrderStatus.Active, (Guid?)tenant.Id.Value), (opened.Value.Order.Status, orders.Only.CompanyId));
        Assert.Equal((tenant.Id, "ana@boasafra.com.br", "Ana Lima", "senha-da-ana"), Assert.Single(administrators.Calls));
        Assert.Equal((CompanyPlan.Ouro, (int?)150), (companies.Saved!.Plan, companies.Saved.MaxPeople));
        // the welcome is asked inside the transaction that opens the company, to leave after the wait for its certificate
        Assert.Equal(new[] { "begin", "add", "settings", "admin", "settings", "audit:tenant.access_until", "audit:tenant.bought", "mail:PortalOpened", "commit" }, journal);
        Assert.Equal(clock.GetUtcNow() + TimeSpan.FromMinutes(12), mails.Rows.Single(row => row.Kind == SiteMailKind.PortalOpened).DueAt);

        Refused.With(await Activate(ticket), "order.already_used", ErrorKind.Conflict);
        Assert.Single(tenants.Tenants);
    }

    [Fact]
    public async Task An_address_taken_after_the_payment_is_refused_without_a_commit()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        gateway.Set("pay_1", PaymentState.Paid);
        await Settle("pay_1");
        journal.Clear();

        var refusing = new FakeTenantStore(journal) { Refusal = TenancyErrors.KeyDuplicate };
        Refused.With(await Activate(ticket, store: refusing), "order.key.taken", ErrorKind.Conflict);
        Assert.Equal(new[] { "begin", "add" }, journal);
    }

    [Fact]
    public async Task Another_address_may_be_chosen_when_the_portal_is_created()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        gateway.Set("pay_1", PaymentState.Paid);
        await Settle("pay_1");

        Assert.Equal("boa-safra-sp", (await Activate(ticket, key: "boa-safra-sp")).Value.Order.Buyer.Key);
    }

    [Fact]
    public async Task The_operation_s_address_is_refused_when_the_portal_is_created_too()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        gateway.Set("pay_1", PaymentState.Paid);
        await Settle("pay_1");
        journal.Clear();

        Refused.With(await Activate(ticket, key: "ops"), "tenant.key.invalid", ErrorKind.Validation);
        Assert.Empty(tenants.Tenants);
        Assert.Equal(new[] { "begin" }, journal);
    }

    [Fact]
    public async Task The_e_mails_of_a_paid_order_are_asked_once_however_many_notices_come()
    {
        await Place(Good);
        gateway.Set("pay_1", PaymentState.Paid);

        await Settle("pay_1");
        await Settle("pay_1");
        await Settle("pay_1");

        // only the notice that took the order to paid asks for the e-mails, inside its transaction; the others find it paid and change nothing
        Assert.Equal(new[] { "begin", "mail:OrderPaid", "mail:OrderSold", "commit" }, journal);
        Assert.Equal(new[] { SiteMailKind.OrderPaid, SiteMailKind.OrderSold }, mails.Rows.Select(row => row.Kind));
    }
}
