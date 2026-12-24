using System.Globalization;
using SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Tenancy.Domain.Orders;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>
/// A renewal blocked, refunded or undone takes back only what it gave, and never turns the company on or off.
/// </summary>
public sealed class RenewalReversalTests : RenewalCases
{
    [Fact]
    public async Task Blocked_renewal_goes_back_to_the_previous_date_plan_and_people()
    {
        var scene = new RenewalScene(Closed);
        await scene.PlacedAsync("boleto");
        Assert.Equal(EntryStatus.Waiting, scene.Order.Entry);
        // the boleto alone opens nothing
        Assert.Equal(Closed, scene.Company.AccessUntil);

        await scene.MoveAsync("Allowed");
        Assert.Equal((new DateOnly(2027, 1, 8), CompanyPlan.Ouro, (int?)150), (scene.Company.AccessUntil, scene.Company.Plan, scene.Company.MaxPeople));

        await scene.MoveAsync("Blocked");

        Assert.Equal((Closed, CompanyPlan.Prata, (int?)50), (scene.Company.AccessUntil, scene.Company.Plan, scene.Company.MaxPeople));
        var undone = scene.Audit.Records.Where(record => record.Action == "tenant.access_until").Last();
        Assert.Equal(("operator-1", "2027-01-08→2026-12-01 · renovação desfeita"), (undone.ActorId, undone.Detail));
        // a renewal of the site is counted by its order, never as a reopening of the operation
        Assert.Equal([(AccessOrigin.Renewal, false), (AccessOrigin.RenewalUndone, false)], scene.History.Changes.Select(change => (change.Origin, change.IsReopening)));

        // paid while the operation keeps it out, it stays out until the operation says otherwise
        await scene.PayAsync();
        Assert.Equal(Closed, scene.Company.AccessUntil);

        // let in again, it reopens once more, from today
        await scene.MoveAsync("Allowed");
        Assert.Equal(new DateOnly(2027, 1, 8), scene.Company.AccessUntil);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Refunded_renewal_goes_back(bool byTheOperation)
    {
        // the operation says where the money is of the orders at its door: the boletos
        var scene = new RenewalScene(Open);
        await scene.PlacedAsync(byTheOperation ? "boleto" : "pix");
        if (byTheOperation) await scene.SayAsync("Paid");
        else await scene.PayAsync();
        Assert.Equal(new DateOnly(2027, 1, 19), scene.Company.AccessUntil);

        if (byTheOperation) Assert.True((await scene.SayAsync("Refunded")).IsSuccess);
        else await scene.GiveBackAsync();

        Assert.Equal(SiteOrderStatus.Refunded, scene.Order.Status);
        Assert.Equal((Open, CompanyPlan.Prata, (int?)50), (scene.Company.AccessUntil, scene.Company.Plan, scene.Company.MaxPeople));
        Assert.Contains(scene.Audit.Records, record => record.Detail == "2027-01-19→2026-12-20 · renovação desfeita");
        Assert.True(scene.Company.IsActive);
    }

    [Fact]
    public async Task Refunded_renewal_never_reopens_again()
    {
        var scene = new RenewalScene(Open);
        await scene.PlacedAsync("boleto");
        await scene.SayAsync("Paid");
        await scene.MoveAsync("Allowed");
        await scene.SayAsync("Refunded");
        await scene.MoveAsync("Blocked");
        Assert.Equal(Open, scene.Company.AccessUntil);

        // let in again, the money that went back opens nothing, and nobody hears that it did
        scene.Journal.Clear();
        Assert.True((await scene.MoveAsync("Allowed")).IsSuccess);
        Assert.DoesNotContain(scene.Journal, line => line.StartsWith("mail:", StringComparison.Ordinal));
        await scene.Renewals.ApplyAsync(scene.Order, "site", CancellationToken.None);

        Assert.Equal((Open, CompanyPlan.Prata, (int?)50), (scene.Company.AccessUntil, scene.Company.Plan, scene.Company.MaxPeople));
        Assert.Null(scene.Order.PreviousPlan);
    }

    [Fact]
    public async Task Undoing_an_older_renewal_after_a_newer_one_takes_back_only_its_own_days()
    {
        var scene = new RenewalScene(Open);
        var (first, second) = await RenewedTwiceAsync(scene);
        Assert.Equal(new DateOnly(2027, 2, 18), scene.Company.AccessUntil);

        await scene.Renewals.RevertAsync(first, "operator-1", CancellationToken.None);

        // the second's days and plan stay: thirty days from where the first started
        Assert.Equal((new DateOnly(2027, 1, 19), CompanyPlan.Diamante, (int?)300), (scene.Company.AccessUntil, scene.Company.Plan, scene.Company.MaxPeople));
        Assert.Contains(scene.Audit.Records, record => record.Detail == "2027-02-18→2027-01-19 · renovação desfeita (só os dias desta renovação)");
        Assert.Equal(AccessOrigin.RenewalDaysTaken, scene.History.Changes[^1].Origin);
        Assert.DoesNotContain(scene.Audit.Records, record => record.Action == "tenant.plan.changed" && record.Detail!.Contains("desfeita", StringComparison.Ordinal));
        // and the second gave, and keeps, what it would have without the first
        var left = scene.Orders.All.Single(order => order.Id == second.Id);
        Assert.Equal((new CompanyTerm(new DateOnly(2027, 1, 19), CompanyPlan.Diamante, 300), new CompanyTerm(Open, CompanyPlan.Prata, 50)), (left.Given, left.Previous));
    }

    [Theory]
    [InlineData("2026-12-20", true)]
    [InlineData("2026-12-20", false)]
    [InlineData("2026-12-01", true)]
    [InlineData("2026-12-01", false)]
    [InlineData(null, true)]
    [InlineData(null, false)]
    public async Task With_every_renewal_given_back_the_company_is_as_it_was_before_the_first(string? until, bool inOrderOfPurchase)
    {
        var start = until is null ? (DateOnly?)null : DateOnly.ParseExact(until, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var scene = new RenewalScene(start);
        var (first, second) = await RenewedTwiceAsync(scene);

        foreach (var undone in inOrderOfPurchase ? [first, second] : new[] { second, first })
            await scene.Renewals.RevertAsync(undone, "operator-1", CancellationToken.None);

        Assert.Equal((start, CompanyPlan.Prata, (int?)50), (scene.Company.AccessUntil, scene.Company.Plan, scene.Company.MaxPeople));
    }

    [Fact]
    public async Task Undoing_a_renewal_after_the_operation_moved_the_date_takes_back_only_its_days()
    {
        var scene = new RenewalScene(Open);
        await scene.PlacedAsync("boleto");
        await scene.MoveAsync("Allowed");
        // the operation gave ten days more by hand
        await scene.Companies.SaveAsync(scene.Company with { AccessUntil = new DateOnly(2027, 1, 29) }, CancellationToken.None);

        await scene.MoveAsync("Blocked");

        Assert.Equal((new DateOnly(2026, 12, 30), CompanyPlan.Ouro, (int?)150), (scene.Company.AccessUntil, scene.Company.Plan, scene.Company.MaxPeople));
        Assert.Null(scene.Order.PreviousPlan);
    }

    [Fact]
    public async Task Taking_back_the_days_never_goes_before_the_date_the_company_had()
    {
        var scene = new RenewalScene(Open);
        await scene.PlacedAsync("boleto");
        await scene.MoveAsync("Allowed");
        // the operation took days away by hand
        await scene.Companies.SaveAsync(scene.Company with { AccessUntil = new DateOnly(2027, 1, 9) }, CancellationToken.None);

        await scene.MoveAsync("Blocked");

        Assert.Equal(Open, scene.Company.AccessUntil);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Renewal_never_turns_the_company_off_or_on(bool isActive)
    {
        var scene = new RenewalScene(Closed, isActive);
        await scene.PlacedAsync("boleto");

        foreach (var entry in new[] { "Allowed", "Blocked", "Waiting", "Allowed" })
        {
            Assert.True((await scene.MoveAsync(entry)).IsSuccess);
            Assert.Equal(isActive, scene.Company.IsActive);
        }

        await scene.PayAsync();
        await scene.GiveBackAsync();
        // the operator's own switch of the company is not the renewal's door
        await scene.FollowAsync(!isActive);

        Assert.Equal(isActive, scene.Company.IsActive);
        Assert.Equal(EntryStatus.Allowed, scene.Order.Entry);
        Assert.DoesNotContain(scene.Audit.Records, record => record.Action is "tenant.reactivated" or "tenant.deactivated");
    }

    /// <summary>One of the Ouro plan for 150 people and, after it, another of the Diamante plan for 300, both paid.</summary>
    private static async Task<(SiteOrder First, SiteOrder Second)> RenewedTwiceAsync(RenewalScene scene)
    {
        var placed = await scene.PlacedAsync("pix");
        await scene.PayAsync();
        var first = scene.Order;
        var second = placed with { Id = Guid.NewGuid(), Plan = CompanyPlan.Diamante, People = 300, Status = SiteOrderStatus.Active };
        await scene.Orders.AddAsync(second, CancellationToken.None);
        await scene.Renewals.ApplyAsync(second, "site", CancellationToken.None);
        return (first, second);
    }
}
