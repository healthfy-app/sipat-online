using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// The one door of the draw: who manages something of the company (the operation inside it, an administrator, a
/// coordinator), with the draw turned on for it. A draw of units out of reach is as if it did not exist.
/// </summary>
public sealed class DrawAccess(ICompanyReach companyReach, LearningActor actor, IDrawDirectory directory, IDrawStore store, AuditedChange changes, TimeProvider clock)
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

    /// <summary>The draw with what happened in one of its rounds, once that is kept; refused when someone else was faster.</summary>
    public async Task<Result<PrizeDraw>> KeepAsync(PrizeDraw draw, Result<DrawPick> pick, CancellationToken cancellationToken)
    {
        if (!pick.IsSuccess) return Result<PrizeDraw>.Failure(pick.Error);
        return await store.TryAddPickAsync(draw.TenantId, draw.Id, pick.Value, cancellationToken)
            ? Result<PrizeDraw>.Success(draw.With(pick.Value))
            : Result<PrizeDraw>.Failure(DrawErrors.Busy);
    }

    public DateTimeOffset Now => clock.GetUtcNow();

    /// <summary>The administrator, coordinator or operator acting, for the record of who started the draw.</summary>
    public string Who => actor.AdministratorId;

    /// <summary>
    /// What is done to a draw, with its line in the platform's audit trail (learning.draw.started, .published, .cancelled…):
    /// both are kept, or neither. A refused change leaves nothing behind.
    /// </summary>
    public Task<Result<PrizeDraw>> ChangeAsync(
        DrawManager manager, string action, Func<CancellationToken, Task<Result<PrizeDraw>>> change, CancellationToken cancellationToken) =>
        changes.RunAsync(
            change,
            draw => new AuditRecord(Who, manager.Company, $"learning.draw.{action}", "prize_draw", draw.Id.ToString("D"), clock.GetUtcNow()),
            cancellationToken);
}
