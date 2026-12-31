using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Observation;
using SipatOnline.Learning.Domain.Participation;
using SipatOnline.Learning.Infrastructure.Participation;
using SipatOnline.Sipats.Contracts;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Learning.Infrastructure.Observation;

/// <summary>The days are found by themselves and not by who they were given to, so one nobody has yet is here too.</summary>
public sealed class EfObservedDays(PlatformDbContext db, DayReading reading) : IObservedDays
{
    public Task<IReadOnlyList<DeliveredDay>> ListAsync(TenantId tenantId, TrainingFreeze freeze, CancellationToken cancellationToken) =>
        ReadAsync(tenantId, Published(tenantId).StillRunning(db, freeze), cancellationToken);

    public async Task<DeliveredDay?> FindAsync(TenantId tenantId, Guid trackId, TrainingFreeze freeze, CancellationToken cancellationToken)
    {
        var day = Published(tenantId).StillRunning(db, freeze).Where(track => track.Id == trackId);
        return (await ReadAsync(tenantId, day, cancellationToken)).FirstOrDefault();
    }

    private IQueryable<LearningTrackEntity> Published(TenantId tenantId) =>
        db.LearningTracks.AsNoTracking().OfCompany(tenantId.Value).Where(track =>
            db.SipatEvents.Any(training => training.Id == track.SipatEventId && training.Status == SipatEventStatus.Published));

    private async Task<IReadOnlyList<DeliveredDay>> ReadAsync(TenantId tenantId, IQueryable<LearningTrackEntity> days, CancellationToken token)
    {
        var trackIds = await days.OrderByDescending(track => track.CreatedAt).Select(track => track.Id).ToListAsync(token);
        return await reading.ReadAsync(tenantId, trackIds, participantId: null, token);
    }
}
