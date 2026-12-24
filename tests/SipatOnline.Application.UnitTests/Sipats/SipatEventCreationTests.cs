using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Application.Sipats;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Application.UnitTests.Sipats;

/// <summary>
/// Who may create a training, what is saved with it and what a refusal leaves behind.
/// </summary>
public sealed class SipatEventCreationTests : SipatEventScene
{
    [Fact]
    public async Task An_administrator_creates_a_draft_for_the_company_of_the_request_and_it_is_audited()
    {
        var tenantId = new TenantId(Guid.NewGuid());
        var world = new World(tenantId, PlatformRoles.ClientAdmin);

        var result = await world.Create().HandleAsync(CreateRequest(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(tenantId, result.Value.TenantId);
        Assert.Equal(SipatEventStatus.Draft, result.Value.Status);
        Assert.Same(result.Value, Assert.Single(world.Store.Events));
        Assert.Equal("sipat.created", Assert.Single(world.Audit.Records).Action);
        Assert.True(world.UnitOfWork.Committed);
    }

    [Fact]
    public async Task Who_it_is_for_is_handed_to_the_store_with_the_training()
    {
        var unit = Guid.NewGuid();
        var world = new World(new TenantId(Guid.NewGuid()), PlatformRoles.ClientAdmin);

        var result = await world.Create().HandleAsync(CreateRequest() with { Targets = [new SipatEventTarget(unit, null)] }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(new SipatEventTarget(unit, null), Assert.Single(world.Store.LastTargets!));
    }

    [Fact]
    public async Task A_refused_audience_creates_and_audits_nothing()
    {
        var world = new World(new TenantId(Guid.NewGuid()), PlatformRoles.ClientAdmin);
        // a company with units says who it is for: nothing said is refused
        world.Audiences.HasUnits = true;

        var result = await world.Create().HandleAsync(CreateRequest(), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("sipat.audience.required", result.Error.Code);
        Assert.Empty(world.Store.Events);
        Assert.Empty(world.Audit.Records);
        Assert.False(world.UnitOfWork.Committed);
    }

    [Fact]
    public async Task One_without_a_title_is_refused_by_the_domain_in_portuguese()
    {
        var world = new World(new TenantId(Guid.NewGuid()), PlatformRoles.ClientAdmin);

        var result = await world.Create().HandleAsync(CreateRequest() with { Title = " " }, CancellationToken.None);

        Assert.Equal(SipatEventErrors.TitleRequired, result.Error);
        Assert.Empty(world.Store.Events);
    }

    [Fact]
    public async Task A_participant_may_not_create_one()
    {
        var world = new World(new TenantId(Guid.NewGuid()), PlatformRoles.Participant);

        var result = await world.Create().HandleAsync(CreateRequest(), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("sipat.forbidden", result.Error.Code);
        Assert.Equal(ErrorKind.Forbidden, result.Error.Kind);
        Assert.Empty(world.Store.Events);
    }
}
