using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>
/// A company bought by boleto is made before the payment and waits at the door, and a payment opens it.
/// </summary>
public sealed class BoletoEntryTests
{
    [Fact]
    public async Task The_boleto_comes_with_its_line_the_entry_starts_to_wait_and_the_e_mail_leaves()
    {
        var scene = new BoletoScene();

        var view = (await scene.PlaceAsync(BoletoScene.Good)).Value;

        Assert.Equal((PaymentMethod.Boleto, FakePaymentGateway.Slip), (view.Order.Method, view.Order.Charge!.Boleto));
        Assert.Equal((SiteOrderStatus.Pending, EntryStatus.Waiting), (scene.Order.Status, scene.Order.Entry));
        // the buyer's page offers the password by this answer: it is the order as it was kept, and not as it was asked
        Assert.Equal(scene.Order, view.Order);
        Assert.Equal(["mail:BoletoIssued"], scene.Journal);
        Assert.Equal([BoletoScene.Address], scene.Ceiling.Taken);
    }

    [Fact]
    public async Task The_password_is_created_before_the_payment_and_the_company_waits_at_the_door()
    {
        var scene = await BoletoScene.IssuedAsync();

        var opened = (await scene.ActivateAsync()).Value;

        var tenant = Assert.Single(scene.Tenants.Tenants);
        Assert.Equal((SiteOrderStatus.Pending, EntryStatus.Waiting, (Guid?)tenant.Id.Value), (opened.Order.Status, opened.Order.Entry, scene.Order.CompanyId));
        Assert.False(scene.Companies.Saved!.IsActive);
        Assert.Equal((150, CompanyScene.Now), (scene.Companies.Saved.MaxPeople, scene.Order.EntryAt));
        // the operation is told, and nobody is welcomed to a portal that does not answer yet
        Assert.Equal(["begin", "add", "settings", "admin", "audit:tenant.bought", "mail:EntryRequested", "commit"], scene.Journal);

        Refused.With(await scene.ActivateAsync(), "order.already_used", ErrorKind.Conflict);
        Assert.Single(scene.Tenants.Tenants);
    }

    [Fact]
    public async Task A_payment_opens_the_door_of_a_company_that_waits()
    {
        var scene = await BoletoScene.WaitingAsync();

        await scene.BankPaysAsync();

        Assert.Equal((SiteOrderStatus.Active, EntryStatus.Allowed, false), (scene.Order.Status, scene.Order.Entry, scene.Order.PaidByHand));
        Assert.True(scene.Companies.Saved!.IsActive);
        Assert.Equal(["begin", "settings", "audit:tenant.reactivated", "settings", "audit:tenant.access_until", "mail:PortalOpened", "mail:OrderPaid", "mail:OrderSold", "commit"],
            scene.Journal);
        Assert.Equal(scene.Clock.Now + TimeSpan.FromMinutes(12), scene.Mails.Rows.Single(row => row.Kind == SiteMailKind.PortalOpened).DueAt);
    }

    [Fact]
    public async Task A_payment_does_not_open_the_door_the_operation_closed()
    {
        var scene = await BoletoScene.WaitingAsync();
        await scene.MoveAsync("Blocked");

        await scene.BankPaysAsync();

        Assert.Equal((SiteOrderStatus.Active, EntryStatus.Blocked), (scene.Order.Status, scene.Order.Entry));
        Assert.False(scene.Companies.Saved!.IsActive);
        Assert.DoesNotContain(scene.Mails.Rows, row => row.Kind == SiteMailKind.PortalOpened);
    }

    [Fact]
    public async Task Paid_or_let_in_before_the_password_the_company_is_born_open()
    {
        var paid = await BoletoScene.IssuedAsync();
        await paid.BankPaysAsync();
        Assert.Equal((SiteOrderStatus.Paid, EntryStatus.Allowed), (paid.Order.Status, paid.Order.Entry));
        Assert.Equal(SiteOrderStatus.Active, (await paid.ActivateAsync()).Value.Order.Status);
        Assert.True(paid.Companies.Saved!.IsActive);

        var allowed = await BoletoScene.IssuedAsync();
        await allowed.MoveAsync("Allowed");
        allowed.Journal.Clear();
        Assert.Equal(SiteOrderStatus.Pending, (await allowed.ActivateAsync()).Value.Order.Status);
        Assert.True(allowed.Companies.Saved!.IsActive);
        Assert.Equal("mail:PortalOpened", allowed.Journal[^2]);
    }

    [Fact]
    public async Task A_payment_that_comes_while_the_password_is_being_created_is_seen()
    {
        var scene = await BoletoScene.IssuedAsync();
        scene.Orders.BeforeActive = async () => await scene.BankPaysAsync();

        var opened = (await scene.ActivateAsync()).Value;

        Assert.Equal((SiteOrderStatus.Active, EntryStatus.Allowed), (opened.Order.Status, opened.Order.Entry));
        Assert.True(scene.Companies.Saved!.IsActive);
        Assert.Contains("mail:PortalOpened", scene.Journal);
        Assert.DoesNotContain("mail:EntryRequested", scene.Journal);
    }

    [Fact]
    public async Task A_company_the_operation_refused_is_not_created()
    {
        var scene = await BoletoScene.IssuedAsync();
        await scene.MoveAsync("Blocked");
        scene.Journal.Clear();

        Refused.With(await scene.ActivateAsync(), "order.entry.blocked", ErrorKind.Conflict);
        Assert.Empty(scene.Tenants.Tenants);
        Assert.Equal(["begin"], scene.Journal);
    }
}
