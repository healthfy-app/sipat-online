using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Distribution;

namespace SipatOnline.Learning.Infrastructure.Distribution;

/// <summary>The days people hold and where they are, read and deleted in the company given (it may not be the request's).</summary>
public sealed class EfAssignedDays(PlatformDbContext db) : IAssignedDays
{
    public async Task<IReadOnlyList<PlacedParticipant>> PlacesAsync(
        Guid tenantId, IReadOnlyCollection<Guid>? participantIds, CancellationToken token)
    {
        var people = db.Users.AsNoTracking().OfCompany(tenantId);
        if (participantIds is not null)
        {
            people = people.Where(user => participantIds.Contains(user.Id));
        }

        return await people.Select(user => new PlacedParticipant(user.Id, user.UnitId, user.SectorId)).ToListAsync(token);
    }

    public async Task<IReadOnlyList<Guid>> StartedAsync(
        Guid tenantId, IReadOnlyCollection<Guid> trackIds, IReadOnlyCollection<Guid> participantIds, CancellationToken token) =>
        await db.LearningProgress.AsNoTracking()
            .OfCompany(tenantId).Where(item => trackIds.Contains(item.TrackId) && participantIds.Contains(item.ParticipantId))
            .Select(item => item.ParticipantId).Distinct().ToListAsync(token);

    public Task<int> RemoveAsync(
        Guid tenantId, IReadOnlyCollection<Guid> trackIds, IReadOnlyCollection<Guid> participantIds, CancellationToken token) =>
        db.LearningAssignments
            .OfCompany(tenantId).Where(item => trackIds.Contains(item.TrackId) && participantIds.Contains(item.ParticipantId) && item.RevokedAt == null)
            .ExecuteDeleteAsync(token);
}
