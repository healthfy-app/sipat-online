using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// The one door of the draw: who manages something of the company (the operation inside it, an administrator, a
/// coordinator), with the draw turned on for it. A draw of units out of reach is as if it did not exist.
/// </summary>
public sealed class DrawAccess(ICompanyReach companyReach, LearningActor actor, IDrawDirectory directory, IDrawStore store, IAuditTrail audit, TimeProvider clock)
{
    public async Task<Result<DrawManager>> ManagerAsync(CancellationToken cancellationToken)
    {
        var reach = await companyReach.CurrentAsync(cancellationToken);
        if (!reach.Manages) return Result<DrawManager>.Failure(DrawErrors.Forbidden);
        var company = actor.Company();
        if (!company.IsSuccess) return Result<DrawManager>.Failure(company.Error);
        return await directory.IsOnAsync(company.Value.Value, cancellationToken)
            ? Result<DrawManager>.Success(new DrawManager(company.Value, reach))
            : Result<DrawManager>.Failure(DrawErrors.Off);
    }

    public async Task<Result<PrizeDraw>> DrawAsync(DrawManager manager, Guid drawId, CancellationToken cancellationToken) =>
        await store.FindAsync(manager.Company.Value, drawId, cancellationToken) is { } draw && manager.Owns(draw.UnitIds)
            ? Result<PrizeDraw>.Success(draw)
            : Result<PrizeDraw>.Failure(DrawErrors.NotFound);

    /// <summary>A draw that still takes rounds: started, not published nor cancelled.</summary>
    public async Task<Result<PrizeDraw>> RunningAsync(DrawManager manager, Guid drawId, CancellationToken cancellationToken)
    {
        var draw = await DrawAsync(manager, drawId, cancellationToken);
        return !draw.IsSuccess || draw.Value.Status == DrawStatus.Running ? draw : Result<PrizeDraw>.Failure(DrawErrors.Closed);
    }

    public DateTimeOffset Now => clock.GetUtcNow();

    /// <summary>The administrator, coordinator or operator acting, for the record of who started the draw.</summary>
    public string Who => actor.AdministratorId;

    /// <summary>What was done to a draw goes in the platform's audit trail too: learning.draw.started, .published, .cancelled.</summary>
    public Task AuditAsync(DrawManager manager, Guid drawId, string action, CancellationToken cancellationToken) =>
        // the draw's stores save on their own before this: the line is kept now, or it would be left with nothing to save it
        audit.WriteNowAsync(new AuditRecord(Who, manager.Company, $"learning.draw.{action}", "prize_draw", drawId.ToString("D"), clock.GetUtcNow()), cancellationToken);
}
