using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws.Mine;

/// <summary>
/// The photo of a prize for a participant: only of a draw of their own urn (the whole company's, or their unit's:
/// <see cref="DrawEntry.UnitOf"/>) that was not cancelled, in a company with the draw on. Any other is as if it did not exist.
/// </summary>
public sealed class GetMyDrawPhoto(LearningActor actor, IDrawDirectory directory, IDrawStore store) : IUseCase<MyDrawPhotoQuery, DrawPhoto>
{
    public async Task<Result<DrawPhoto>> HandleAsync(MyDrawPhotoQuery query, CancellationToken cancellationToken)
    {
        var participant = actor.Participant();
        if (!participant.IsSuccess) return Result<DrawPhoto>.Failure(participant.Error);
        var tenantId = participant.Value.Tenant.Value;
        var me = participant.Value.Id;
        if (!await directory.IsOnAsync(tenantId, cancellationToken) ||
            (await directory.PeopleAsync(tenantId, [me], cancellationToken)).GetValueOrDefault(me) is not { } person ||
            await store.FindAsync(tenantId, query.DrawId, cancellationToken) is not { } draw ||
            draw.Status == DrawStatus.Cancelled ||
            !draw.IsFor(DrawEntry.UnitOf(draw.EntryOf(me), person.UnitId)))
        {
            return Result<DrawPhoto>.Failure(DrawErrors.NotFound);
        }

        return await store.PhotoAsync(tenantId, draw.Id, query.Prize, cancellationToken) is { } photo
            ? Result<DrawPhoto>.Success(photo)
            : Result<DrawPhoto>.Failure(DrawErrors.NotFound);
    }
}
