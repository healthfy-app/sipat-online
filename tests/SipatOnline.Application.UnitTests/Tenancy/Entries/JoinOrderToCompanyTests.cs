using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Entries;

/// <summary>
/// A customer who bought again through the common checkout, joined by the operation to the company it already has: the order
/// becomes a renewal of it, and a company the order had opened is turned off, never deleted.
/// </summary>
public sealed class JoinOrderToCompanyTests
{
    /// <summary>Thirty days from today, the ninth, since Aurora had closed.</summary>
    private static readonly DateOnly Renewed = new(2027, 1, 8);

    [Fact]
    public async Task Paid_order_joined_renews_the_existing_company()
    {
        var scene = new JoinScene();
        var order = await scene.PaidAsync();

        var line = await scene.JoinAsync(order.Id);

        Assert.True(line.IsSuccess);
        var joined = scene.Order(order.Id);
        Assert.Equal((scene.ExistingId, scene.ExistingId, "aurora"), (joined.RenewsCompanyId, joined.CompanyId, joined.Buyer.Key));
        // it has its company now: there is no password to create
        Assert.Equal(SiteOrderStatus.Active, joined.Status);
        Assert.Equal((Renewed, CompanyPlan.Ouro, (int?)150), (scene.Existing.AccessUntil, scene.Existing.Plan, scene.Existing.MaxPeople));
        Assert.Equal((JoinScene.Closed, CompanyPlan.Prata, (int?)50), (joined.PreviousAccessUntil, joined.PreviousPlan, joined.PreviousPeople));
        Assert.True(line.Value.Order.IsRenewal);
        Assert.Null(line.Value.Known);
        var record = scene.Audit.Records.Single(record => record.Action == "order.joined");
        Assert.Equal(("operator-1", "site_order", order.Id.ToString("D"), scene.ExistingId), (record.ActorId, record.SubjectType, record.SubjectId, record.TenantId?.Value));
        Assert.Equal("commit", scene.Journal[^1]);
    }

    [Fact]
    public async Task Waiting_boleto_joined_renews_when_paid()
    {
        var scene = new JoinScene();
        var order = await scene.WaitingBoletoAsync();

        Assert.True((await scene.JoinAsync(order.Id)).IsSuccess);

        // the boleto alone opens nothing: it waits as any renewal does
        Assert.Equal(JoinScene.Closed, scene.Existing.AccessUntil);
        Assert.Equal((EntryStatus.Waiting, true), (scene.Order(order.Id).Entry, scene.Order(order.Id).IsRenewal));

        Assert.True((await scene.SayAsync(order.Id, "Paid")).IsSuccess);

        Assert.Equal((Renewed, CompanyPlan.Ouro), (scene.Existing.AccessUntil, scene.Existing.Plan));
        Assert.Equal(EntryStatus.Allowed, scene.Order(order.Id).Entry);
        Assert.True(scene.Existing.IsActive);
    }

    [Fact]
    public async Task Waiting_boleto_joined_renews_when_let_in()
    {
        var scene = new JoinScene();
        var order = await scene.WaitingBoletoAsync();
        await scene.JoinAsync(order.Id);

        Assert.True((await scene.MoveAsync(order.Id, "Allowed")).IsSuccess);

        Assert.Equal(Renewed, scene.Existing.AccessUntil);
    }

    [Fact]
    public async Task Company_made_by_the_order_is_turned_off_not_deleted()
    {
        var scene = new JoinScene();
        var order = await scene.PaidWithItsCompanyAsync();

        Assert.True((await scene.JoinAsync(order.Id)).IsSuccess);

        // still there, with everything it had, but off
        Assert.False(scene.Made.IsActive);
        Assert.Equal(("aurora-2", CompanyPlan.Ouro), (scene.Made.Key, scene.Made.Plan));
        Assert.True(scene.Existing.IsActive);
        Assert.Equal(Renewed, scene.Existing.AccessUntil);
        // from now on the order acts on the company it renews
        Assert.Equal(scene.ExistingId, scene.Order(order.Id).CompanyId);
        Assert.Contains(scene.Audit.Records, record => record.Action == "tenant.deactivated" && record.TenantId?.Value == scene.MadeId);
        var joined = scene.Audit.Records.Single(record => record.Action == "tenant.joined");
        Assert.Equal((scene.MadeId, scene.ExistingId.ToString("D")), (joined.TenantId?.Value, joined.SubjectId));
        Assert.Equal($"aurora-2→aurora · pedido {order.Number}", joined.Detail);
    }

    [Fact]
    public async Task A_made_company_that_cannot_be_turned_off_still_leaves_the_record_and_tells_the_operation()
    {
        // the company the order opened is no longer there to be turned off
        var scene = new JoinScene();
        var gone = Guid.NewGuid();
        var order = await scene.NewAsync(order => order with { Status = SiteOrderStatus.Active, PaidAt = CompanyScene.Now, CompanyId = gone });

        Assert.True((await scene.JoinAsync(order.Id)).IsSuccess);

        Assert.Equal(Renewed, scene.Existing.AccessUntil);
        Assert.Equal((gone, "tenant.status.not_found"), Assert.Single(scene.Alarm.Raised));
        var joined = scene.Audit.Records.Single(record => record.Action == "tenant.joined");
        Assert.Equal((gone, $"aurora-2→aurora · pedido {order.Number} · não foi desligada (tenant.status.not_found)"), (joined.TenantId?.Value, joined.Detail));
        Assert.DoesNotContain(scene.Audit.Records, record => record.Action == "tenant.deactivated");
    }

    [Fact]
    public async Task Order_already_a_renewal_cannot_be_joined_again()
    {
        var scene = new JoinScene();
        var order = await scene.PaidAsync();
        await scene.JoinAsync(order.Id);
        scene.Journal.Clear();

        Refused.With(await scene.JoinAsync(order.Id), "entry.join.renewal", ErrorKind.Conflict);

        Assert.Empty(scene.Journal);
        Assert.Equal(Renewed, scene.Existing.AccessUntil);
    }

    [Fact]
    public async Task Unknown_company_is_not_found()
    {
        var scene = new JoinScene();
        var order = await scene.PaidAsync();

        Refused.With(await scene.JoinAsync(order.Id, Guid.NewGuid()), "entry.join.company_not_found", ErrorKind.NotFound);

        Assert.Empty(scene.Journal);
        Assert.False(scene.Order(order.Id).IsRenewal);
    }

    [Fact]
    public async Task Inactive_company_is_refused()
    {
        var scene = new JoinScene(isActive: false);
        var order = await scene.PaidAsync();

        Refused.With(await scene.JoinAsync(order.Id), "entry.join.company_inactive", ErrorKind.Conflict);

        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task Refunded_order_is_refused()
    {
        var scene = new JoinScene();
        var order = await scene.NewAsync(order => order with { Status = SiteOrderStatus.Refunded, PaidAt = CompanyScene.Now });

        Refused.With(await scene.JoinAsync(order.Id), "entry.join.refunded", ErrorKind.Conflict);

        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task The_company_the_order_opened_itself_is_refused()
    {
        var scene = new JoinScene();
        var order = await scene.PaidWithItsCompanyAsync();

        Refused.With(await scene.JoinAsync(order.Id, scene.MadeId), "entry.join.same_company", ErrorKind.Conflict);

        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task Unknown_order_is_not_found()
    {
        var scene = new JoinScene();

        Refused.With(await scene.JoinAsync(Guid.NewGuid()), "entry.not_found", ErrorKind.NotFound);
    }
}
