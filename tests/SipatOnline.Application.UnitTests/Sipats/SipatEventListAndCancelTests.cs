using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Application.Sipats;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Application.UnitTests.Sipats;

/// <summary>
/// Listing the trainings of the company of the request, finding one and cancelling it.
/// </summary>
public sealed class SipatEventListAndCancelTests : SipatEventScene
{
    [Fact]
    public async Task The_list_is_the_store_s_page()
    {
        var tenantId = new TenantId(Guid.NewGuid());
        var world = new World(tenantId, PlatformRoles.ClientAdmin);
        var training = CreateEvent(tenantId);
        world.Store.Events.Add(training);

        var result = await world.List().HandleAsync(new ListSipatEventsRequest(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value.TotalCount);
        Assert.Equal(training.Id, Assert.Single(result.Value.Items).Id);
    }

    [Theory]
    [InlineData(-1, 50)]
    [InlineData(0, 0)]
    [InlineData(0, 101)]
    public async Task A_page_out_of_bounds_is_refused_in_portuguese(int offset, int limit)
    {
        var world = new World(new TenantId(Guid.NewGuid()), PlatformRoles.ClientAdmin);

        var result = await world.List().HandleAsync(new ListSipatEventsRequest(offset, limit), CancellationToken.None);

        Assert.Equal("sipat.invalid_page", result.Error.Code);
        Assert.Equal("A paginação deve ter deslocamento não negativo e limite entre 1 e 100.", result.Error.Message);
        Assert.Equal(0, world.Store.Reads);
    }

    // without a company the company filter is off: the store would answer with every company's trainings
    [Fact]
    public async Task Without_a_company_nothing_is_read()
    {
        var world = new World(null, PlatformRoles.ClientAdmin);
        var training = CreateEvent(new TenantId(Guid.NewGuid()));
        world.Store.Events.Add(training);

        var listed = await world.List().HandleAsync(new ListSipatEventsRequest(), CancellationToken.None);
        var found = await world.Get().HandleAsync(new GetSipatEventQuery(training.Id), CancellationToken.None);

        Assert.Equal("tenant.context.required", listed.Error.Code);
        Assert.Equal("tenant.context.required", found.Error.Code);
        Assert.Equal(0, world.Store.Reads);
    }

    [Fact]
    public async Task One_that_is_not_there_is_not_found()
    {
        var world = new World(new TenantId(Guid.NewGuid()), PlatformRoles.ClientAdmin);

        var result = await world.Get().HandleAsync(new GetSipatEventQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal("sipat.not_found", result.Error.Code);
        Assert.Equal(ErrorKind.NotFound, result.Error.Kind);
    }

    [Fact]
    public async Task Cancelling_twice_is_a_conflict_and_records_nothing()
    {
        var tenantId = new TenantId(Guid.NewGuid());
        var world = new World(tenantId, PlatformRoles.ClientAdmin);
        var training = CreateEvent(tenantId);
        world.Store.Events.Add(training);

        var first = await world.Cancel().HandleAsync(new CancelSipatEventCommand(training.Id), CancellationToken.None);
        var second = await world.Cancel().HandleAsync(new CancelSipatEventCommand(training.Id), CancellationToken.None);
        var back = await world.Reactivate().HandleAsync(new ReactivateSipatEventCommand(training.Id), CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.Equal("sipat.cancelled", second.Error.Code);
        Assert.Equal(ErrorKind.Conflict, second.Error.Kind);
        Assert.Equal(SipatEventStatus.Draft, back.Value.Status);
        Assert.Equal(new[] { "sipat.cancelled", "sipat.reactivated" }, world.Audit.Records.Select(record => record.Action));
    }
}
