using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Application.Sipats;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Application.UnitTests.Sipats;

/// <summary>
/// Who may change which training, and the dates a change may not pass, the last day of the company included.
/// </summary>
public sealed class SipatEventChangeTests : SipatEventScene
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_coordinator_changes_only_the_trainings_that_are_theirs(bool theirs)
    {
        var tenantId = new TenantId(Guid.NewGuid());
        var world = new World(tenantId, PlatformRoles.Participant, CompanyReach.Coordinator([Guid.NewGuid()]));
        world.Store.Owned = theirs;
        var training = CreateEvent(tenantId);
        world.Store.Events.Add(training);

        var renamed = await world.Update().HandleAsync(
            new UpdateSipatEventCommand(training.Id, CreateRequest() with { Title = "Outro nome" }), CancellationToken.None);
        var cancelled = await world.Cancel().HandleAsync(new CancelSipatEventCommand(training.Id), CancellationToken.None);

        Assert.Equal(theirs, renamed.IsSuccess);
        Assert.Equal(theirs, cancelled.IsSuccess);
        if (theirs) return;
        Assert.Equal("sipat.forbidden", renamed.Error.Code);
        Assert.Equal("sipat.forbidden", cancelled.Error.Code);
        Assert.Equal(SipatEventStatus.Draft, training.Status);
        Assert.Empty(world.Audit.Records);
    }

    [Fact]
    public async Task A_change_that_breaks_the_dates_saves_nothing()
    {
        var tenantId = new TenantId(Guid.NewGuid());
        var world = new World(tenantId, PlatformRoles.ClientAdmin);
        var training = CreateEvent(tenantId);
        world.Store.Events.Add(training);

        var result = await world.Update().HandleAsync(
            new UpdateSipatEventCommand(training.Id, CreateRequest() with { EndsAt = CurrentTime }), CancellationToken.None);

        Assert.Equal("sipat.schedule.invalid", result.Error.Code);
        Assert.Empty(world.Store.Saved);
        Assert.Empty(world.Audit.Records);
    }

    [Fact]
    public async Task An_ended_training_of_a_company_with_a_term_stays_as_it_was()
    {
        var tenantId = new TenantId(Guid.NewGuid());
        var world = new World(tenantId, PlatformRoles.ClientAdmin) { Term = new CompanyAccess(DateOnly.FromDateTime(CurrentTime.AddDays(10).Date)) };
        // its last day was yesterday: the panel saves the UTC midnight that began today
        var ended = SipatEvent.Reconstitute(Guid.NewGuid(), tenantId,
            new SipatEventData("SIPAT", null, CurrentTime.AddDays(-3), new DateTimeOffset(CurrentTime.Date, TimeSpan.Zero)),
            CurrentTime.AddDays(-5), SipatEventStatus.Cancelled).Value;
        world.Store.Events.Add(ended);

        var renamed = await world.Update().HandleAsync(
            new UpdateSipatEventCommand(ended.Id, CreateRequest() with { Title = "Outro nome" }), CancellationToken.None);
        var back = await world.Reactivate().HandleAsync(new ReactivateSipatEventCommand(ended.Id), CancellationToken.None);

        Assert.Equal("sipat.training_ended", renamed.Error.Code);
        Assert.Equal("sipat.training_ended", back.Error.Code);
        Assert.Equal(SipatEventStatus.Cancelled, ended.Status);
        Assert.Empty(world.Store.Saved);
        Assert.Empty(world.Audit.Records);
    }

    [Fact]
    public async Task No_training_ends_after_the_company_s_last_day()
    {
        var tenantId = new TenantId(Guid.NewGuid());
        // open through tomorrow: a training may end at the midnight after it, and not a day later
        var world = new World(tenantId, PlatformRoles.ClientAdmin) { Term = new CompanyAccess(DateOnly.FromDateTime(CurrentTime.AddDays(1).Date)) };
        var training = CreateEvent(tenantId);
        world.Store.Events.Add(training);

        var created = await world.Create().HandleAsync(CreateRequest() with { EndsAt = CurrentTime.AddDays(3) }, CancellationToken.None);
        var moved = await world.Update().HandleAsync(
            new UpdateSipatEventCommand(training.Id, CreateRequest() with { EndsAt = CurrentTime.AddDays(3) }), CancellationToken.None);

        Assert.Equal("sipat.training_after_access", created.Error.Code);
        Assert.Equal(ErrorKind.Conflict, moved.Error.Kind);
        Assert.Single(world.Store.Events);
        Assert.Empty(world.Store.Saved);
        Assert.Empty(world.Audit.Records);
    }

    [Fact]
    public async Task One_still_running_past_a_shortened_term_is_cancelled_and_brought_back()
    {
        var tenantId = new TenantId(Guid.NewGuid());
        // open through today; the training runs until after tomorrow
        var world = new World(tenantId, PlatformRoles.ClientAdmin) { Term = new CompanyAccess(DateOnly.FromDateTime(CurrentTime.Date)) };
        var training = CreateEvent(tenantId);
        world.Store.Events.Add(training);

        var cancelled = await world.Cancel().HandleAsync(new CancelSipatEventCommand(training.Id), CancellationToken.None);
        var back = await world.Reactivate().HandleAsync(new ReactivateSipatEventCommand(training.Id), CancellationToken.None);

        Assert.True(cancelled.IsSuccess);
        Assert.True(back.IsSuccess);
        Assert.Equal(new[] { "sipat.cancelled", "sipat.reactivated" }, world.Audit.Records.Select(record => record.Action));
    }
}
