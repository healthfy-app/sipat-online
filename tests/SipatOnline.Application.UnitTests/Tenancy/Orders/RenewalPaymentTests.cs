using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders.Charging;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>
/// A paid renewal reopens or extends the same company, once, with the plan and people of the new order.
/// </summary>
public sealed class RenewalPaymentTests : RenewalCases
{
    [Fact]
    public async Task Paid_renewal_of_a_closed_company_reopens_for_thirty_days_from_today()
    {
        var scene = new RenewalScene(Closed);
        await scene.PlacedAsync("pix");

        Assert.True((await scene.PayAsync()).IsSuccess);

        Assert.Equal(new DateOnly(2027, 1, 8), scene.Company.AccessUntil);
        // the same company, and no other was made
        Assert.Single(scene.Tenants.Tenants);
        Assert.DoesNotContain("add", scene.Journal);
        Assert.Equal((scene.CompanyId, scene.CompanyId), (scene.Order.RenewsCompanyId, scene.Order.CompanyId));
        var record = scene.Audit.Records.Single(record => record.Action == "tenant.access_until");
        Assert.Equal(("site", "2026-12-01→2027-01-08 · renovação"), (record.ActorId, record.Detail));
    }

    [Fact]
    public async Task Paid_renewal_of_an_open_company_adds_thirty_days()
    {
        var scene = new RenewalScene(Open);
        await scene.PlacedAsync("pix");

        await scene.PayAsync();

        Assert.Equal(new DateOnly(2027, 1, 19), scene.Company.AccessUntil);
        Assert.Equal(Open, scene.Order.PreviousAccessUntil);
    }

    [Fact]
    public async Task Of_two_renewals_paid_at_the_same_instant_the_second_adds_its_days_to_the_first()
    {
        var scene = new RenewalScene(Open);
        await scene.PlacedAsync("pix");
        scene.Companies.WhileWaiting = async companies =>
        {
            companies.WhileWaiting = null;
            await companies.SaveAsync(scene.Company with { AccessUntil = Open.AddDays(30) }, CancellationToken.None);
        };

        await scene.PayAsync();

        Assert.Equal(Open.AddDays(60), scene.Company.AccessUntil);
        Assert.Equal(Open.AddDays(30), scene.Order.PreviousAccessUntil);
    }

    [Fact]
    public async Task Renewal_takes_plan_and_people_of_the_new_order()
    {
        var scene = new RenewalScene(Closed);
        await scene.PlacedAsync("pix");

        await scene.PayAsync();

        Assert.Equal((CompanyPlan.Ouro, (int?)150), (scene.Company.Plan, scene.Company.MaxPeople));
        Assert.Equal((CompanyPlan.Prata, (int?)50), (scene.Order.PreviousPlan, scene.Order.PreviousPeople));
        Assert.Contains(scene.Audit.Records, record => record.Action == "tenant.plan.changed");
        Assert.Contains(scene.Audit.Records, record => record.Action == "tenant.people_limit.changed");
    }

    [Fact]
    public async Task Applying_twice_adds_once()
    {
        var scene = new RenewalScene(Open);
        await scene.PlacedAsync("pix");
        await scene.PayAsync();

        await scene.Renewals.ApplyAsync(scene.Order, "site", CancellationToken.None);
        await scene.PayAsync();
        await scene.SayAsync("Paid");

        Assert.Equal(new DateOnly(2027, 1, 19), scene.Company.AccessUntil);
        Assert.Equal(Open, scene.Order.PreviousAccessUntil);
        Assert.Single(scene.Audit.Records, record => record.Action == "tenant.access_until");
    }

    [Fact]
    public async Task Renewal_order_cannot_be_activated()
    {
        var scene = new RenewalScene(Closed);
        await scene.PlacedAsync("pix");
        await scene.PayAsync();
        scene.Journal.Clear();

        Refused.With(await scene.ActivateAsync(), "order.already_used", ErrorKind.Conflict);

        Assert.Single(scene.Tenants.Tenants);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task Paid_renewal_is_told_its_new_date_and_never_asked_for_a_password()
    {
        var scene = new RenewalScene(Closed);
        await scene.PlacedAsync("pix");
        await scene.PayAsync();

        var letter = await new OrderPaidLetter(scene.Orders, new FakeOrderTickets(), new FakeMailDesk(), scene.Companies, new FakePortalAddresses())
            .WriteAsync(scene.Order.Id, CancellationToken.None);

        Assert.NotNull(letter);
        Assert.Contains("Sua SIPAT está aberta de novo até 08/01/2027", string.Join(' ', letter.Content.Opening));
        Assert.DoesNotContain("senha", letter.Content.Action!.Label, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(scene.Mails.Rows, row => row.Kind == SiteMailKind.PortalOpened);
    }
}
